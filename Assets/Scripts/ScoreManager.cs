using UnityEngine;
using TMPro;  // pentru textul UI-din stanga

public class ScoreManager : MonoBehaviour
{
    ///variabila globala
    public static ScoreManager instance;

    //textul din UI unde scriem scorul
    public TMP_Text scoreText;

    //scorul total actual
    private int totalScore = 0;

    void Awake()
    {
        // daca exista deja un ScoreManager,il stergem pe cel nou (ca sa fie doar unul)
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;  // setam aceasta instanta ca principala
        UpdateScoreText();///afisez scorul initial
    }

    // adaug puncte la scor
    public void AddScore(int points)
    {
        ///sa fim siguri ca nu se adauga valori negative
        if (points < 0) points = 0;
        totalScore += points;
        UpdateScoreText();  // actualizare text
    }

    // actualizez textul cu scorul curent
    private void UpdateScoreText()
    {
        if (scoreText != null)
        {
            scoreText.text = "Score: " + totalScore;
        }
    }
}
