using UnityEngine;

public class settings : MonoBehaviour
{
    public GameObject prefabToToggle;
    private bool isPrefabActive = false;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        DontDestroyOnLoad(gameObject);
        if (prefabToToggle != null)
        {
            prefabToToggle.SetActive(false);
        }
    }

    // Update is called once per frame
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Tab))
        {
            if (prefabToToggle != null)
            {
                isPrefabActive = !isPrefabActive;
                prefabToToggle.SetActive(isPrefabActive);
            }
        }
    }
}
