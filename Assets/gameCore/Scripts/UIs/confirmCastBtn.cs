using UnityEngine;
using System.Collections.Generic;
using UnityEngine.UI;
using System.Collections;

public class confirmCastBtn : MonoBehaviour
{

    public Animator animator;
    public bool isCasting = false;

    void Awake()
    {
        animator = GetComponent<Animator>();
    }
    public void setConfirmbtnElement(SpellElement elm, bool isModified)
    {
        animator.ResetTrigger("earth");
        animator.ResetTrigger("fire");
        animator.ResetTrigger("ice");
        animator.ResetTrigger("lightning");
        animator.ResetTrigger("nature");
        animator.ResetTrigger("otherworldly");
        animator.ResetTrigger("water");
        animator.ResetTrigger("wind");
        animator.ResetTrigger("def");
        animator.SetBool("isCasting", false);
        
        if (isModified) { 
            animator.SetBool("isCasting", true);
            switch (elm)
            {
            case SpellElement.Earth:
                animator.SetTrigger("earth");
                break;
            case SpellElement.Fire:
                animator.SetTrigger("fire");
                break;
            case SpellElement.Ice:
                animator.SetTrigger("ice");
                break;
            case SpellElement.Lightning:
                animator.SetTrigger("lightning");
                break;
            case SpellElement.Nature:
                animator.SetTrigger("nature");
                break;
            case SpellElement.Otherworldly:
                animator.SetTrigger("otherworldly");
                break;
            case SpellElement.Water:
                animator.SetTrigger("water");
                break;
            case SpellElement.Wind:
                animator.SetTrigger("wind");
                break;
            default:
                break;
            }
        }
        else
        {
            animator.SetBool("isCasting", true);
            animator.SetTrigger("def");
        }
    }

}
        