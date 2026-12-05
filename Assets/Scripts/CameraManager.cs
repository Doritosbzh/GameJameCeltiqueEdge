using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

public class CameraManager : MonoBehaviour
{
    #region variables
    #region SceneSingleton
    public static CameraManager Instance { get; private set; }
    #endregion //SceneSingleton
    //currentViewPoint
    Transform _viewPoint = null;

    #endregion //variables

    #region functions
    public void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    public void SetViewPoint(Transform viewPoint)
    {
        _viewPoint = viewPoint;
        transform.SetPositionAndRotation(_viewPoint.position, _viewPoint.rotation);
        transform.SetParent(_viewPoint);
    }

    #endregion //functions
}
