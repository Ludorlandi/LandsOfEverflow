using UnityEngine;
using echo17.EndlessBook;

// Script ponte tra Game Creator e EndlessBook.
// Le istruzioni "Invoke Method" di Game Creator possono chiamare solo metodi senza parametri,
// mentre EndlessBook richiede parametri (stato, tempi...): questi due metodi li nascondono.
public class BookController : MonoBehaviour
{
    public EndlessBook book;
    public float turnTime = 1f;

    public void OpenBook()
    {
        if (book == null || book.CurrentState == EndlessBook.StateEnum.OpenMiddle) return;
        book.SetState(EndlessBook.StateEnum.OpenMiddle);
    }

    public void TurnPage()
    {
        if (book == null || book.IsTurningPages) return;
        book.TurnForward(turnTime);
    }
}
