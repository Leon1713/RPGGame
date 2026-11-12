using UnityEngine;

public class MovingPlatformSwitch : Puzzle
{
    public MovingPlatform platform;
    public override void OnDamaged(DamageData data)
    {
        if(data.element == GameplayTags.Element.thunder)
        {
            platform.isPowered = (platform.isPowered) ? false : true;
        }
    }
}
