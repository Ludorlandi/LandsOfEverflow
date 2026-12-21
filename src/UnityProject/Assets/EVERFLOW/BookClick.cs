using UnityEngine;
using UnityEngine.InputSystem;

public class BookClick : MonoBehaviour
{
    void Update()
    {
        if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame) return;

        Ray ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());

        if (Physics.Raycast(ray, out RaycastHit hit) && hit.collider.gameObject == gameObject)
        {
            Debug.Log("Apro il libro");
            GetComponent<BookController>().OpenBook();
        }
    }
}