using UnityEngine;
using UnityEngine.UI;

/*
 * Simple GUI display : scores and team turn
 */

public class GUIManager : MonoBehaviour
{

    #region Singleton
    static GUIManager instance = null;
    public static GUIManager Instance
    {
        get
        {
            if (instance == null)
                instance = FindObjectOfType<GUIManager>();
            return instance;
        }
    }
    #endregion

    Transform whiteToMoveTr = null;
    Transform blackToMoveTr = null;
    Transform winnerTr = null;

    Text winnerText = null;
    Text whiteScoreText = null;
    Text blackScoreText = null;

    // Use this for initialization
    void Awake()
    {
        whiteToMoveTr = transform.Find("WhiteTurnText");
        blackToMoveTr = transform.Find("BlackTurnText");
        winnerTr = transform.Find("WinnerText");

        whiteToMoveTr.gameObject.SetActive(false);
        blackToMoveTr.gameObject.SetActive(false);
        winnerTr.gameObject.SetActive(false);

        whiteScoreText = transform.Find("WhiteScoreText").GetComponent<Text>();
        blackScoreText = transform.Find("BlackScoreText").GetComponent<Text>();
        winnerText = transform.Find("WinnerText").GetComponent<Text>();

        ChessGameManager.Instance.OnPlayerTurn += DisplayTurn;
        ChessGameManager.Instance.OnScoreUpdated += UpdateScore;
    }

    void DisplayTurn(bool isWhiteMove)
    {
        whiteToMoveTr.gameObject.SetActive(isWhiteMove);
        blackToMoveTr.gameObject.SetActive(!isWhiteMove);
    }
    public void DisplayWinner(string name)
    {
        winnerTr.gameObject.SetActive(true);
        whiteScoreText.text = string.Format("Winner is " + name);
    }
    public void HideWinner()
    {
        winnerTr.gameObject.SetActive(false);
    }

    void UpdateScore(uint whiteScore, uint blackScore)
    {
        whiteScoreText.text = string.Format("White : {0}", whiteScore);
        blackScoreText.text = string.Format("Black : {0}", blackScore);
    }
}
