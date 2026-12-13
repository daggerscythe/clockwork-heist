using UnityEngine;

// the upgrades the black market sells in the order the run keeps them
public enum Upgrade { TeleportCooldown, TeleportRange, QuieterWalk, HackRange, MaxHealth }

// one thing on sale with a price for each tier
[System.Serializable]
public class ShopItem
{
    public string title; // name in the list
    [TextArea] public string description; // smaller line under the name
    public bool isUpgrade; // ticked for upgrades and off for gadgets
    public bool isTonic; // ticked for the health tonic which goes in the bag
    public Ability gadget; // which gadget one purchase gives
    public Upgrade upgrade; // which upgrade one purchase raises by a tier
    public int[] prices; // coins for each tier in order and a gadget only uses the first
}

// every item the black market sells with its prices so they can be tuned in the inspector
[CreateAssetMenu(fileName = "ShopStock", menuName = "Clockwork Heist/Shop Stock")]
public class ShopStock : ScriptableObject
{
    public ShopItem[] items =
    {
        new ShopItem { title = "Sticky Teleport", description = "Throw it and arrive wherever it comes to rest.", gadget = Ability.StickyTeleport, prices = new[] { 40 } },
        new ShopItem { title = "Decoy", description = "A ghost copy of you that calls guards over.", gadget = Ability.Decoy, prices = new[] { 30 } },
        new ShopItem { title = "Sleep Dart", description = "Puts any guard to sleep with one silent hit.", gadget = Ability.SleepDart, prices = new[] { 20 } },
        new ShopItem { title = "Hack Kit", description = "Hacks one security camera for good.", gadget = Ability.HackKit, prices = new[] { 50 } },
        new ShopItem { title = "Health Tonic", description = "Drink it with H for 50 health.", isTonic = true, prices = new[] { 40 } },
        new ShopItem { title = "Teleport Cooldown", description = "Teleport recharges 0.5 s faster per tier.", isUpgrade = true, upgrade = Upgrade.TeleportCooldown, prices = new[] { 80, 120 } },
        new ShopItem { title = "Teleport Range", description = "Teleport reaches 3 m further.", isUpgrade = true, upgrade = Upgrade.TeleportRange, prices = new[] { 100 } },
        new ShopItem { title = "Quieter Walk", description = "Walking is heard 2 m away instead of 4 m.", isUpgrade = true, upgrade = Upgrade.QuieterWalk, prices = new[] { 90 } },
        new ShopItem { title = "Hack Range", description = "Hack cameras from 15 m away instead of 10 m.", isUpgrade = true, upgrade = Upgrade.HackRange, prices = new[] { 70 } },
        new ShopItem { title = "Max Health", description = "25 more health for the rest of the run.", isUpgrade = true, upgrade = Upgrade.MaxHealth, prices = new[] { 100 } },
    };
}