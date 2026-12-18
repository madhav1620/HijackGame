using UnityEngine;

public sealed class RunnerFeedback : MonoBehaviour
{
    float impact;
    public float Offset {get; private set;}
    public float strength=.65f;
    public void Land(float level) => impact=Mathf.Min(1,impact+level);
    public void ClearImpact() { impact=Offset=0; }
    void Update()
    {
        impact=Mathf.MoveTowards(impact,0,Time.unscaledDeltaTime*4.5f);
        Offset=-strength*.075f*Mathf.Sin(impact*Mathf.PI)*impact;
    }
}
