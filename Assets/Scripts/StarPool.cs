using UnityEngine;
using System.Collections.Generic;

public class StarPool
{
    private GameObject prefab;
    private Queue<GameObject> pool = new Queue<GameObject>();
    private Transform poolRoot;

    public StarPool(GameObject prefab, int initial, Transform parent)
    {
        this.prefab = prefab;
        poolRoot = new GameObject(prefab.name + "_Pool").transform;
        poolRoot.SetParent(parent, false);

        for (int i = 0; i < initial; i++)
        {
            var go = GameObject.Instantiate(prefab, poolRoot);
            go.SetActive(false);
            pool.Enqueue(go);
        }
    }

    public GameObject Get(Vector3 pos)
    {
        GameObject go = pool.Count > 0 ? pool.Dequeue() : GameObject.Instantiate(prefab);
        go.transform.SetParent(null);
        go.transform.position = pos;
        go.SetActive(true);
        return go;
    }

    public void Return(GameObject go)
    {
        go.SetActive(false);
        go.transform.SetParent(poolRoot, false);
        pool.Enqueue(go);
    }
}
