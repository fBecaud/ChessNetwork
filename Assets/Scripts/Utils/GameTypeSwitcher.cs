using System.Collections;
using System.Collections.Generic;
using Managers;
using UnityEngine;

public class GameTypeSwitcher : MonoBehaviour
{
    [SerializeField] private SceneSwapper.GameType gameType;
    [SerializeField] private RequestManager.PlayerType playerType;
    void Start()
    {
        SceneSwapper sceneSwapper = SceneSwapper.GetInstance();
        sceneSwapper.SetGameType(gameType);

        if (gameType == SceneSwapper.GameType.Client)
            ((ClientRequestManager)sceneSwapper.GetRequestManager()).playerType = playerType;
    }

}
