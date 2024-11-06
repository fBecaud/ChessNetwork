using System;
using UnityEngine;
using UnityEngine.Serialization;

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
            Application.runInBackground = true;
        }

        [SerializeField] private GameObject serverPrefab;
        [SerializeField] private GameObject clientPrefab;

        private GameObject instantiatePrefab;

        private Network network;
        private RequestManager requestManager;
        private GameType currentGameType = GameType.None;
        public string Nickname = "";

        public enum GameType
        {
            Server,
            Client,
            None
        }

        public RequestManager GetRequestManager()
        {
            return requestManager;

        }
        public Network GetNetwork() { return network; }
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
                case GameType.Server:
                    instantiatePrefab = Instantiate(serverPrefab, transform);
                    network = instantiatePrefab.GetComponent<ServerNetwork>();
                    requestManager = instantiatePrefab.GetComponent<ServerRequestManager>();
                    break;

                case GameType.Client:
                    instantiatePrefab = Instantiate(clientPrefab, transform);
                    network = instantiatePrefab.GetComponent<ClientNetwork>();
                    requestManager = instantiatePrefab.GetComponent<ClientRequestManager>();
                    break;

            }

            if (requestManager != null) requestManager.self.nickName = Nickname;
        }

        public static bool IsAlreadyLoaded(string _sceneName)
        {
            return UnityEngine.SceneManagement.SceneManager.GetActiveScene() != UnityEngine.SceneManagement.SceneManager.GetSceneByName(_sceneName);
        }
        public static void ChangeScene(string _sceneName)
        {
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene() != UnityEngine.SceneManagement.SceneManager.GetSceneByName(_sceneName))
                UnityEngine.SceneManagement.SceneManager.LoadScene(_sceneName);
        }
        public static void ChangeSceneForceReload(string _sceneName)
        {
                UnityEngine.SceneManagement.SceneManager.LoadScene(_sceneName);
        }

    }
}