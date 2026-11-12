using UnityEngine;
using UnityEngine.UI;

public class BossHealthLerp : MonoBehaviour
{
    public Slider bossSlider;
    public Slider bossFillLerp;
    public float lerpAmt;
    private float sliderMax;
    private float currentFill;

    private void Awake()
    {
        bossFillLerp.maxValue = 1;
        bossFillLerp.minValue = 0;

        sliderMax = bossSlider.maxValue;
        currentFill = 1;
    }

    private void Update()
    {
        float currentSliderVal = bossSlider.value / bossSlider.maxValue;
        currentFill = Mathf.Lerp(currentFill, currentSliderVal, lerpAmt * Time.deltaTime);
        currentFill = Mathf.Clamp(currentFill, 0, 1f);
        bossFillLerp.value = currentFill; 

    }
}
