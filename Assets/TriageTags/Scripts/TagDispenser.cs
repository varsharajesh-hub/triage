using UnityEngine;

// One slot in the bag. It always holds one tag: when you take it, a new one appears.
public class TagDispenser : MonoBehaviour
{
    // Which tag prefab this slot makes (e.g. Tag_Red).
    public TriageTag tagPrefab;

    void Start()
    {
        Refill();   // put the first tag in the slot when the scene starts
    }

    public void Refill()
    {
        // Create a tag at this slot, as a child so it moves with the bag.
        TriageTag tag = Instantiate(tagPrefab, transform.position, transform.rotation, transform);
        tag.dispenser = this;   // tell the tag which slot to refill when it's taken
    }
}