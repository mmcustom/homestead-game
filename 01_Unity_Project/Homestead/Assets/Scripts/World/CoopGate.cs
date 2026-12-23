using UnityEngine;

// The chicken run's front gate (free range, Mike 2026-12-22: it opens by itself). It sits on its hinge post and swings out into the yard while
// free range is on and the pop door is open, from when the birds come out until they are in at 7:30, and swings shut otherwise.
public class CoopGate : MonoBehaviour
{
    public const float OpenAngle = 100f;   // swung out against the run
    const float SwingDegreesPerSecond = 90f;

    int coopId;
    bool placed;

    public void Bind(int id) => coopId = id;

    void Update()
    {
        WoodPileState coop = LivestockManager.FindCoop(coopId);
        float hour = TimeManager.Instance != null ? TimeManager.Instance.HourOfDay : 12f;
        bool open = coop != null && FreeRangeRules.GateOpen(ChickenCoop.FreeRange(coop), ChickenCoop.DoorShut(coop), hour);
        Quaternion target = Quaternion.Euler(0f, open ? OpenAngle : 0f, 0f);
        transform.localRotation = placed ? Quaternion.RotateTowards(transform.localRotation, target, SwingDegreesPerSecond * Time.deltaTime) : target;
        placed = true; // the first frame snaps (a rebuilt coop doesn't swing its gate again)
    }
}
