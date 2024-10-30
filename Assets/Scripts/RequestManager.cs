using System.Net.Sockets;
using UnityEngine;

public class RequestManager : MonoBehaviour
{
    #region Members
    [SerializeField]
    ChessGameManager chessGameManager;
    #endregion
    #region Enums

    public enum PlayerRole
    {
        White,
        Black,
        Spectator
    }

    #endregion
    
    #region structs
    
        public struct Player
        {
            public Socket playerSocket;
            public PlayerRole playerRole;
        }
    
    #endregion
    
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    bool PlayMove(byte[] _move, ChessGameManager.EChessTeam _team) 
    {
        ChessGameManager.Move move;
        move.from = _move[0];
        move.to = _move[1]; 
        if(chessGameManager.GetBoardState().IsValidMove(_team, move))
            return false;
        chessGameManager.PlayTurn(move);
        return true;
    }



}
