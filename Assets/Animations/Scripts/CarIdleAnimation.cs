using UnityEngine;

public class MainCarAnimation : StateMachineBehaviour
{
    [SerializeField]
    private GlobalSettings global;

    private PlayerController playerController;
    private int previousState;

    // OnStateEnter is called when a transition starts and the state machine starts to evaluate this state
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        //playerController = animator.transform.gameObject.GetComponent<PlayerController>();

        //switch (previousState)
        //{
        //    case -1:
        //        playerController.Move(-1);
        //        break;
        //    case 1:
        //        playerController.Move(1);
        //        break;
        //    default:
        //        break;
        //}
    }

    // OnStateUpdate is called on each Update frame between OnStateEnter and OnStateExit callbacks
    override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (!global.IsRunning())
            return;

        playerController = animator.transform.gameObject.GetComponent<PlayerController>();

        if (Input.GetKeyDown(KeyCode.LeftArrow) && playerController.GetLane() != -1)
        {
            animator.SetTrigger("switch-left");
            previousState = -1;
        }
        else if (Input.GetKeyDown(KeyCode.RightArrow) && playerController.GetLane() != 2)
        {             
            animator.SetTrigger("switch-right");
            previousState = 1;
        }


    }

    // OnStateExit is called when a transition ends and the state machine finishes evaluating this state
    //override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    //{
    //    
    //}

    // OnStateMove is called right after Animator.OnAnimatorMove()
    //override public void OnStateMove(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    //{
    //    // Implement code that processes and affects root motion
    //}

    // OnStateIK is called right after Animator.OnAnimatorIK()
    //override public void OnStateIK(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    //{
    //    // Implement code that sets up animation IK (inverse kinematics)
    //}
}
