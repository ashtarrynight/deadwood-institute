using UnityEngine;

// Put on an invisible wall. Blocks the way until Open() is called.
[RequireComponent(typeof(Collider2D))]
public class Gate : MonoBehaviour
{
    public bool IsOpen { get; private set; }

    // Hook this up to the spawner's "On All Defeated" event.
    public void Open()
    {
        IsOpen = true;
        GetComponent<Collider2D>().enabled = false;
        Debug.Log("Gate opened");
    }
}