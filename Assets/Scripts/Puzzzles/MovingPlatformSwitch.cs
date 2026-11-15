using UnityEngine;

public class MovingPlatformSwitch : Puzzle
{
    private Material baseMaterial;
    public MovingPlatform platform;

    public Material activatedMat;

    private void Start()
    {
        baseMaterial = this.GetComponent<Renderer>().sharedMaterial;
    }
    public override void OnDamaged(DamageData data)
    {
        if(data.element == GameplayTags.Element.thunder)
        {
            platform.isPowered = (platform.isPowered) ? false : true;
            this.GetComponent<Renderer>().material = (platform.isPowered) ? activatedMat : baseMaterial;
        }
    }
}
