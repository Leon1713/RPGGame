using UnityEngine;

public static class GameplayTags
{
    public static class State
    {
        public const string grounded = "state.grounded";
        public const string onIce = "state.on_ice";
        public const string hit = "state.hit";
        public const string hit_anim = "state.hit_anim";
        public const string hitStun = "state.hit_stun";
        public const string shieldBroken = "state.shield_broken";
        public const string dead = "state.dead";
        public const string attacking = "state.combat.attacking";
        public const string jumping = "state.movement.jumping";
        public const string airborne = "state.movement.airborne";
    }
    public static class Cooldown
    {
        public const string meleeAttack = "cooldown.melee_attack";
        public const string jump = "cooldown.jump";
    }
    public static class Locked
    {
        public const string movementLock = "lock.movement";
        public const string jumpLock = "lock.jump";
    }
    public static class Counter
    {
        public const string countAirJump = "count.air_jump";
    }
    public static class Element
    {
        public const string none = "element.none";
        public const string fire = "element.fire";
        public const string frost = "element.frost";
        public const string thunder = "element.thunder";
    }

    public static class StatusEffect
    {
        public const string burning = "status.burning";
        public const string frozen = "status.frozen";
        public const string stunned = "status.stunned";
        public const string thunder_chain_source = "status.thunder_chain_source";
    }
    public static class Weapon
    {
        public const string melee = "weapon.melee";
        public const string range = "weapon.range";
        public const string ranged = "weapon.ranged";
    }

    public static class Puzzle
    {
        // ice puzzle
        public const string water = "puzzle.water";
        public const string ice = "puzzle.ice";
        // electric puzzle
        public const string on = "puzzle.on";
        public const string off = "puzzle.off";
        //fire puzzle
        public const string burn = "puzzle.burn";

    }
    public static class Shield
    {
        public const string fire = "shield.fire";
        public const string frost = "shield.frost";
        public const string thunder = "shield.thunder";
    }
}
