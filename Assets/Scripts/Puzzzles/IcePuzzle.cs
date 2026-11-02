using UnityEngine;

[RequireComponent(typeof(Collider))]
[RequireComponent(typeof(IceSurface))]
[RequireComponent(typeof(FreezableWaterBridge))]
[RequireComponent(typeof(TagSystem))]
public class IcePuzzle : Puzzle
{
    // acts as a listener for interaction events and triggers the freezing/melting of the ice bridge
    TagSystem tags;

    public string defaultState = GameplayTags.Puzzle.ice; // solid;
    public override void OnDamaged(DamageData damage)
    {
        if(damage.element == GameplayTags.Element.fire)
        {
            tags.remove(GameplayTags.Puzzle.ice);
            tags.add(GameplayTags.Puzzle.water);
        }
        else if(damage.element == GameplayTags.Element.frost)
        {
            tags.add(GameplayTags.Puzzle.ice);
            tags.remove(GameplayTags.Puzzle.water);
        }
    }
    void OnHandleTagAdded(string tag)
    {
       switch(tag)
        {
            case GameplayTags.Puzzle.ice:
                GetComponent<FreezableWaterBridge>().Freeze();
                break;
            case GameplayTags.Puzzle.water:
                GetComponent<FreezableWaterBridge>().Melt();
                break;
        }
    }

    private void Awake()
    {
        DamageData damageData = new DamageData(20, GameplayTags.Element.fire);
        tags = GetComponent<TagSystem>();
        if(!tags.has(defaultState))
        {
           tags.add(defaultState);
            if(defaultState == GameplayTags.Puzzle.ice)
            {
                GetComponent<FreezableWaterBridge>().currentProgress = 1.0f;
            }
            else if(defaultState == GameplayTags.Puzzle.water)
            {
                GetComponent<FreezableWaterBridge>().currentProgress = 0.0f;
            }
        }
        tags.onTagAdded += OnHandleTagAdded;
        tags.onTagIncrement += OnHandleTagAdded;

        OnDamaged(damageData);

    }

    private void Update()
    {
    }
    private void OnDestroy()
    {
        tags.onTagAdded -= OnHandleTagAdded;
        tags.onTagIncrement -= OnHandleTagAdded;
    }
}
