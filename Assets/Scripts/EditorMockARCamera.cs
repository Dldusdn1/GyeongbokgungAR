using UnityEngine;

public class EditorMockARCamera : MonoBehaviour
{
    public float moveSpeed = 3.0f;
    public float lookSpeed = 2.0f;

    private float rotationX = 0f;
    private float rotationY = 0f;

    void Start()
    {
        // 에디터 환경에서만 작동하도록 제한
        if (!Application.isEditor)
        {
            Destroy(this);
            return;
        }
        
        Vector3 rot = transform.localRotation.eulerAngles;
        rotationX = rot.x;
        rotationY = rot.y;
    }

    void Update()
    {
        // 우클릭 유지 시 카메라 회전 (스마트폰 기울임 모방)
        if (Input.GetMouseButton(1))
        {
            rotationX -= Input.GetAxis("Mouse Y") * lookSpeed;
            rotationY += Input.GetAxis("Mouse X") * lookSpeed;
            transform.localRotation = Quaternion.Euler(rotationX, rotationY, 0);
        }

        // WASD 이동 (스마트폰을 들고 현실 공간을 걷는 동작 모방)
        float moveX = Input.GetAxis("Horizontal") * moveSpeed * Time.deltaTime;
        float moveZ = Input.GetAxis("Vertical") * moveSpeed * Time.deltaTime;
        float moveY = 0f;

        if (Input.GetKey(KeyCode.E)) moveY = moveSpeed * Time.deltaTime; // 위로 이동
        if (Input.GetKey(KeyCode.Q)) moveY = -moveSpeed * Time.deltaTime; // 아래로 이동

        transform.Translate(new Vector3(moveX, moveY, moveZ));
    }
}