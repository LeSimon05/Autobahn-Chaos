using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class AnimationIdleBehaviour : StateMachineBehaviour
{
    [SerializeField] private bool triggerNextTwoAnimators = false;

    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {        
        MainMenuUIController menuUI = GameObject.FindGameObjectWithTag("Menu Controller").GetComponent<MainMenuUIController>();
        menuUI.GetNextAnimator().SetTrigger("Start");
        if (triggerNextTwoAnimators)
        {
            menuUI.GetNextAnimator().SetTrigger("Start");
        }
    }
}
