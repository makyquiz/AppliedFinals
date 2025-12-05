using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class GameUI : MonoBehaviour
{
    public MathPhysicsCube player;   
    public TMP_Text timerText;      
    public TMP_Text hpText;       
    public GameObject winPopup;    
    public GameObject losePopup;  

    private float timer = 10f;     
    private bool gameEnded = false;

    void Update()
    {
        if (gameEnded) return;

        timer -= Time.deltaTime;
        if (timer <= 0f)
        {
            gameEnded = true;
            ShowLose();
        }

        if (timerText != null)
            timerText.text = $"Time: {timer:F1}";

        if (hpText != null && player != null)
            hpText.text = $"HP: {player.lives}";

        if (player != null && player.lives <= 0 && !gameEnded)
        {
            gameEnded = true;
            ShowLose();
        }

        if (player != null && player.reachedGoal && !gameEnded)
        {
            gameEnded = true;
            ShowWin();
        }
    }

    void ShowWin()
    {
        if (winPopup != null)
            winPopup.SetActive(true);
        Invoke(nameof(ResetScene), 3f); 
    }

    void ShowLose()
    {
        if (losePopup != null)
            losePopup.SetActive(true);
        Invoke(nameof(ResetScene), 3f); 
    }

    void ResetScene()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
