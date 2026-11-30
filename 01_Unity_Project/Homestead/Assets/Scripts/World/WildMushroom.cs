using UnityEngine;

// Forest F3: a single wild mushroom (or a clump) on the woods floor, scattered by Homestead > Place Wild Mushrooms with a stable id. Picked
// by hand with no tool. It's only there in its season (MushroomRules.InSeason), and a picked one comes back after a few days if the season
// is still on; WildMushroomManager keeps track. Not on the map: these are chance finds, unlike the forage patches.
public class WildMushroom : MonoBehaviour, IInteractable
{
    [SerializeField] int id;
    [SerializeField] MushroomRules.Kind kind;

    public int Id => id;
    public MushroomRules.Kind MushroomKind => kind;

    public void Setup(int value, MushroomRules.Kind mushroomKind)
    {
        id = value;
        kind = mushroomKind;
    }

    string ItemId => MushroomRules.ItemFor(kind);

    public string InteractionPrompt
    {
        get
        {
            InventoryManager inventory = InventoryManager.Instance;
            ItemDefinition item = ItemDatabase.Get(ItemId);
            bool room = inventory != null && item != null && inventory.Player.SpaceFor(item) > 0;
            string name = MushroomRules.Name(kind);
            return room ? $"Pick {name}" : $"{name}  — no room to carry more";
        }
    }

    public bool CanInteract(PlayerController player) => InventoryManager.Instance != null && ItemDatabase.Get(ItemId) != null;

    public void Interact(PlayerController player)
    {
        InventoryManager inventory = InventoryManager.Instance;
        if (inventory == null)
            return;
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayOnNextAdd(SoundCue.Forage);
        if (inventory.AddToPlayer(ItemId, MushroomRules.WildYield(kind)) < 1)
            return;
        if (WildMushroomManager.Instance != null)
            WildMushroomManager.Instance.MarkTaken(this);
        else
            gameObject.SetActive(false);
    }
}
