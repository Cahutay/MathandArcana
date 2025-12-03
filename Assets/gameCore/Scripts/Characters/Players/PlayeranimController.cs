using UnityEngine;
using UnityEngine.InputSystem; 

public class PlayeranimController : MonoBehaviour
{
    private Animator animator;
    public SpriteRenderer sr;
    [SerializeField] public Healthscript health;
    [SerializeField] public ManaScript mana;
    [SerializeField] public ExperienceScript xp;
    
    
    void Start()
    {
        animator = GetComponent<Animator>();
        sr = GetComponent<SpriteRenderer>();
    }

    public void moveDirection(Vector3Int direction, Vector3Int curr)
    { 
        Vector3Int diff = direction - curr;
        int x = Mathf.Clamp(diff.x, -1, 1);
        int y = Mathf.Clamp(diff.y, -1, 1);
        animator.ResetTrigger("Up");
        animator.ResetTrigger("Down");
        animator.ResetTrigger("Left");
        animator.ResetTrigger("Right");
        animator.ResetTrigger("UpRight");
        animator.ResetTrigger("UpLeft");
        
        animator.ResetTrigger("Idle");
        switch ((x,y))
        {
            case (0, 1):
                animator.SetTrigger("Up");
                break;
            case (0, -1):
                animator.SetTrigger("Down");
                break;
            case (1, 0):
                animator.SetTrigger("Right");
                break;
            case(-1, 0):
                animator.SetTrigger("Left");
                break;
            case(1,1):
                animator.SetTrigger("UpRight");
                break;
            case(-1,1):
                animator.SetTrigger("UpLeft");
                break;
            case(1,-1):
                animator.SetTrigger("Right");
                break;
            case(-1,-1):
                animator.SetTrigger("Left");
                break;
            default:
                animator.SetTrigger("Idle");
                break;
        }

    }

    public void straightCast(Vector3Int direction, Vector3Int curr, SpellElement element)
    {
        
        Vector3Int diff = direction - curr;
        int x = Mathf.Clamp(diff.x, -1, 1);
        int y = Mathf.Clamp(diff.y, -1, 1);
        Vector3 castDir = new Vector3(x, y, 0);
        animator.ResetTrigger("fireSC");
        animator.ResetTrigger("iceSC");
        animator.ResetTrigger("lightningSC");
        animator.ResetTrigger("earthSC");
        animator.ResetTrigger("windSC");
        animator.ResetTrigger("waterSC");
        animator.ResetTrigger("otherworldySC");
        animator.ResetTrigger("natureSC");


        flipCast(castDir);
        switch (element)
        {
            case SpellElement.Fire:
                animator.SetTrigger("fireSC");
                break;
            case SpellElement.Ice:
                animator.SetTrigger("iceSC");
                break;
            case SpellElement.Lightning:
                animator.SetTrigger("lightningSC");
                break;
            case SpellElement.Earth:
                animator.SetTrigger("earthSC");
                break;
            case SpellElement.Wind:
                animator.SetTrigger("windSC");
                break;
            case SpellElement.Water:
                animator.SetTrigger("waterSC");
                break;
            case SpellElement.Otherworldly:
                animator.SetTrigger("otherworldySC");
                break;
            case SpellElement.Nature:
                animator.SetTrigger("natureSC");
                break;
            default:
                animator.SetTrigger("Idle");
                break;
        }

    }

    public void flipCast(Vector3 direction)
    {
        if (sr == null) return;

        if (direction.x > 0)
            sr.flipX = true;
        else if (direction.x < 0)
            sr.flipX = false;
        
    }
    public void isIdle()
    {
       animator.SetTrigger("Idle");
       animator.SetBool("isMoving", false);
       animator.SetBool("casting", false);
       sr.flipX = false;
    }
    public void isMoving()
    {
        animator.SetBool("isMoving", true);
    }
    public void isCasting()
    {
        animator.SetBool("casting", true);
    }

    void Update()
    {

        if (Keyboard.current.hKey.wasPressedThisFrame)
            health.TakeDamage(10);

        if (Keyboard.current.jKey.wasPressedThisFrame)
            health.Heal(10);

        if (Keyboard.current.mKey.wasPressedThisFrame)
            mana.UseMana(15);

        if (Keyboard.current.nKey.wasPressedThisFrame)
            mana.RestoreMana(15);
        if (Keyboard.current.eKey.wasPressedThisFrame)
            xp.AddExperience(999999999);
    }
}
