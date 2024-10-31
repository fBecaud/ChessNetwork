using System.Collections;
using System.Collections.Generic;
using Managers;
using UnityEngine;

public class GameTypeSwitcher : MonoBehaviour
{
    [SerializeField] private SceneSwapper.GameType gameType;
    void Start()
    {
        SceneSwapper.GetInstance().SetGameType(gameType);
    }

}
