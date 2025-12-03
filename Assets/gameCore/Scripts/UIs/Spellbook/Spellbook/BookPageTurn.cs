using UnityEngine;
using System.Collections;

public class BookPageTurn : MonoBehaviour
{
    public Animator flipRight;
    public Animator flipLeft;
    public GameObject[] pages;
    private int currentPage = 0;

    public float flipDuration = 0.6f; // length of your animation

    public void NextPage()
    {
        // safety
        if (currentPage >= pages.Length - 1) return;

        pages[currentPage].SetActive(false);
        currentPage++;

        StartCoroutine(PlayFlipRight());
    }

    public void PreviousPage()
    {
        // safety
        if (currentPage <= 0) return;

        pages[currentPage].SetActive(false);
        currentPage--;

        StartCoroutine(PlayFlipLeft());
    }

    IEnumerator PlayFlipRight()
    {
        flipRight.gameObject.SetActive(true);  // show animation

        yield return new WaitForSeconds(flipDuration);

        pages[currentPage].SetActive(true);       // show the resulting page
        flipRight.gameObject.SetActive(false); // hide animation
    }

    IEnumerator PlayFlipLeft()
    {
        flipLeft.gameObject.SetActive(true);  // show animation
        yield return new WaitForSeconds(flipDuration);
        pages[currentPage].SetActive(true);       // show the resulting page
        yield return new WaitForSeconds(0.1f);
        flipLeft.gameObject.SetActive(false); // hide animation
    }
}
