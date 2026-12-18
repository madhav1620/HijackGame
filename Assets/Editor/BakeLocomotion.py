"""Bake the upstream PFNN on straight, flat trajectories for a local preview.

Source: ianxmason/Fewshot_Learning_of_Homogeneous_Human_Locomotion_Styles
Mason et al., Computer Graphics Forum 37(7), pp. 143–153 (2018).
Keep the upstream learned data and derived preview local.
"""
from pathlib import Path
import argparse
import numpy as np


def bake(folder, style, speed):
    def load(name):
        return np.fromfile(folder / f"{name}.bin", dtype="<f4")

    net = dict(np.load(folder / "network.npz"))
    mx, sx, my, sy = (load(name) for name in ("Xmean", "Xstd", "Ymean", "Ystd"))
    adapter_in = load(f"{style}_W0").reshape(30, 512)
    adapter_out = load(f"{style}_W2").reshape(512, 30)
    adapter_bias = load(f"{style}_b")

    def phase_parameters(values):
        result = []
        for index in range(50):
            segment, blend = divmod(index * 4 / 50, 1)
            a, b, c, d = (values[(int(segment) + k) % 4] for k in (-1, 0, 1, 2))
            result.append(b + .5 * blend * (c-a + blend * (2*a-5*b+4*c-d + blend*(3*(b-c)+d-a))))
        return result

    weights = [phase_parameters(net[f"L{i:03}_W"]) for i in range(3)]
    biases = [phase_parameters(net[f"L{i:03}_b"]) for i in range(3, 6)]
    adapter = [load(f"{style}_W1_{i:03}") for i in range(50)]
    if not np.allclose(weights[0][12].ravel(), load("W0_012"), atol=1e-6):
        raise ValueError("Phase interpolation differs from upstream")

    def elu(x):
        return np.maximum(x, 0) + np.expm1(np.minimum(x, 0))

    x = mx.copy()
    x[:12] = x[24:36] = 0
    x[12:24] = np.arange(-6, 6) * speed / 6
    x[36:48] = 1
    phase = 0.
    frames = []
    for step in range(700):
        i = min(int(phase % 1 * 50), 49)
        h = elu(weights[0][i] @ ((x-mx)/sx) + biases[0][i])
        r = adapter_out @ (adapter[i] * (adapter_in @ h)) + adapter_bias
        h = elu(weights[1][i] @ h + biases[1][i] + r)
        y = (weights[2][i] @ h + biases[2][i]) * sy + my
        pose = y[28:121].reshape(31, 3)
        vel = y[121:214].reshape(31, 3)
        x[48:141] = .5*(x[48:141] + vel.ravel() + pose.ravel())
        x[50:141:3] -= y[1]
        x[141:] = vel.ravel()
        if not np.isfinite(y).all() or not 0 < y[3] < .15:
            raise ValueError(f"Unstable motion at frame {step}: {y[:4]}")
        frames.append((phase, pose.copy()))
        phase += float(y[3])
    phases = np.array([f[0] for f in frames])
    poses = np.stack([f[1] for f in frames])
    # Use the last complete cycle and align its phase zero to left heel strike.
    end = int(phases[-1])
    ts = end-2 + np.arange(60)/60
    cycle = np.stack([np.interp(ts, phases, poses[:, j, k])
                      for j in range(31) for k in range(3)], axis=1).reshape(60, 31, 3)
    cycle = np.roll(cycle, -int(cycle[:, 9, 2].argmax()), axis=0)
    signals = []
    for shoulder, elbow, wrist, ankle in [(25,26,27,9),(18,19,20,4)]:
        upper = cycle[:,elbow]-cycle[:,shoulder]
        lower = cycle[:,wrist]-cycle[:,elbow]
        pitch = np.degrees(np.arctan2(-upper[:,2], -upper[:,1]))
        cosine = (upper*lower).sum(axis=1)/(np.linalg.norm(upper,axis=1)*np.linalg.norm(lower,axis=1))
        bend = np.degrees(np.arccos(np.clip(cosine,-1,1)))
        foot = cycle[:, ankle, 2]
        signals.append(np.stack((pitch-pitch.mean(),bend-bend.mean(),(foot-foot.mean())*.5),axis=-1))
    result = np.stack(signals, axis=1)
    # Soften phase-bin discontinuities without changing the cycle timing.
    result = (np.roll(result,1,axis=0)+2*result+np.roll(result,-1,axis=0))*.25
    print(style, "ranges", result.min(axis=0), result.max(axis=0))
    return np.concatenate((result,result[:1]),axis=0)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("parameter_folder", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    np.stack([bake(args.parameter_folder,"neu",2.8),
              bake(args.parameter_folder,"Crouched",1.84)]).astype("<f4").tofile(args.output)
