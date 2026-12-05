using System.Data.SqlTypes;
using UnityEngine;

public class ButtonHandler : MonoBehaviour
{
    bool isReady = false;

    public void SetReady()
    {
        isReady = !isReady;
        //GameManager.instance.SetReady(isReady);
    }
}
