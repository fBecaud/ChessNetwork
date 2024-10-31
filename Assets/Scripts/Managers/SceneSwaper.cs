using System;
using UnityEngine;

namespace Managers
{
    public class SceneSwapper : MonoBehaviour
    {
        //Singleton
        private static SceneSwapper instance;
        public static SceneSwapper GetInstance() { return instance; }

        private void Start()
        {
            instance = this;
        }

        [SerializeField] private GameObject serverPrefab;
        [SerializeField] private GameObject clientPrefab;

        private GameObject instantiatePrefab;
        
        private Network network;
        private RequestManager requestManager;
        private GameType currentGameType = GameType.None;

        public enum GameType
        {
            Server,
            Client,
            None
        }
        

        public RequestManager GetRequestManager() { return requestManager;}
        public Network GetNetwork() { return network;}
        public void SetGameType(GameType _gameType)
        {
            if (_gameType == currentGameType) return;
            
            currentGameType = _gameType;

            if (instantiatePrefab)
            {
                Destroy(instantiatePrefab);
                network = null;
                requestManager = null;
            }
            
            switch (currentGameType)
            {
                case GameType.Client:
                    instantiatePrefab = Instantiate(clientPrefab,transform);
                    network = instantiatePrefab.GetComponent<ClientNetwork>();
                    requestManager = instantiatePrefab.GetComponent<ClientRequestManager>();
                    break;
                
                case GameType.Server:
                    instantiatePrefab = Instantiate(serverPrefab,transform);
                    network = instantiatePrefab.GetComponent<ServerNetwork>();
                    requestManager = instantiatePrefab.GetComponent<ServerRequestManager>();
                    break;
            }
            
            
        }
        
        public static void ChangeScene(string sceneName)
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene(sceneName);
        }

    }
}