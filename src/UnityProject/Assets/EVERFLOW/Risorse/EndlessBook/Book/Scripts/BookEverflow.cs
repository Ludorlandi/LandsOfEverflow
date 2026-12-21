
using UnityEngine;
using echo17.EndlessBook;
using GameCreator.Runtime.Variables;

public class BookController : MonoBehaviour
{
    public EndlessBook book;
    public LocalNameVariables variables;

    private bool hasOpened = false;

    private const string OPEN_VARIABLE = "OpenBook";

    private void OnEnable()
    {
        if (variables != null)
            variables.Register(OnVariableChanged);
    }

    private void OnDisable()
    {
        if (variables != null)
            variables.Unregister(OnVariableChanged);
    }

    private void OnVariableChanged(string variableName)
    {
        if (variableName != OPEN_VARIABLE) return;

        bool shouldOpen = (bool) variables.Get(OPEN_VARIABLE);

        if (shouldOpen)
            OpenBook();
    }

    public void OpenBook()
    {
        if (hasOpened || book == null) return;

        book.SetState(EndlessBook.StateEnum.OpenMiddle);
        hasOpened = true;
    }
}
