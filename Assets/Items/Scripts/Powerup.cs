using System.Collections;
using UnityEngine;

/// <summary>
/// Abstract base for all placeable items that react to player contact.
/// Only reacts to the HERO (tag "Hero"). Sidekicker passes through.
/// Port of Godot Powerup.cs (Area2D → Trigger Collider2D).
/// </summary>
[RequireComponent(typeof(Collider2D))]
public abstract class Powerup : MonoBehaviour, IPlaceableItem
{
    [Header("Powerup Settings")]
    [SerializeField] protected bool  isReusable   = false;
    [SerializeField] protected float cooldownTime  = 0.5f;

    // IPlaceableItem
    public ItemData ItemData { get; set; }

    protected int _rotationIndex;
    private   bool _onCooldown;

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Only the hero can interact with placed items
        if (!other.CompareTag("Hero")) return;
        TryActivate();
    }

    private void TryActivate()
    {
        if (_onCooldown) return;
        Activate();

        if (isReusable)
            StartCoroutine(CooldownRoutine());
        else
            Destroy(gameObject);
    }

    private IEnumerator CooldownRoutine()
    {
        _onCooldown = true;
        yield return new WaitForSeconds(cooldownTime);
        _onCooldown = false;
    }

    public void SetRotationIndex(int index)
    {
        _rotationIndex       = index;
        transform.rotation   = Quaternion.Euler(0f, 0f, index * 90f);
    }

    protected abstract void Activate();
}
