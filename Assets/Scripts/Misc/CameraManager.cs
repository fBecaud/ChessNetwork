using UnityEngine;

/*
 * Simple static camera
 */

public class CameraManager : MonoBehaviour
{
    [SerializeField]
    private Transform lookAt = null;
    [SerializeField]
    private float lookAtZ = 0.5f;
    [SerializeField]
    private float height = 32f;

	void Update ()
    {
        Vector3 position = transform.position;
        position.y = height;
        transform.position = position;
        transform.LookAt(lookAt.position + Vector3.up * lookAtZ);
	}
    void ChangeSide()
    {
        Vector3 position = transform.position;
        position.z = -position.z;
        transform.position = position;
    }
    public void SetPOV(ChessGameManager.EChessTeam _team)
    {

        Vector3 position = transform.position;
        if ((transform.position.z < 0 && _team == ChessGameManager.EChessTeam.Black) ||
           (transform.position.z > 0 && (_team == ChessGameManager.EChessTeam.White || _team == ChessGameManager.EChessTeam.None)))
        {
            ChangeSide();
        }
    }


}
