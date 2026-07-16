using System.Collections.Generic;
using UnityEngine;

public class Pool
{
    private readonly Stack<GameObject> objectStack = new Stack<GameObject>();
    private readonly HashSet<GameObject> pooledObjects = new HashSet<GameObject>();
    private readonly HashSet<GameObject> pendingObjects = new HashSet<GameObject>();
    private readonly GameObject prefab;
    private readonly GameObject poolGameObject;
    private readonly PoolManager poolManager;

    public Pool(GameObject prefab, PoolManager poolManager)
    {
        this.prefab = prefab;
        this.poolManager = poolManager;

        poolGameObject = new GameObject(prefab.name + "_Pool");
        poolGameObject.transform.SetParent(poolManager.transform);
    }

    public GameObject Get()
    {
        while (objectStack.Count > 0)
        {
            GameObject instance = objectStack.Pop();
            pooledObjects.Remove(instance);

            if (instance != null)
            {
                instance.transform.SetParent(null);
                instance.SetActive(true);

                return instance;
            }

            Debug.LogWarning($"[Pool] GameObject '{prefab.name}' has been destroyed!");
        }

        // Create new instance if stack is empty
        GameObject newInstance = GameObject.Instantiate(prefab);
        newInstance.SetActive(false);
        ReturnToPool returnToPool = newInstance.GetComponent<ReturnToPool>();
        if (returnToPool == null)
        {
            returnToPool = newInstance.AddComponent<ReturnToPool>();
        }

        returnToPool.pool = this;
        return newInstance;
    }

    /// Return object back to the pool.
    public void AddToPool(GameObject obj)
    {
        if (obj == null
            || pooledObjects.Contains(obj)
            || !pendingObjects.Add(obj)
            || poolManager == null)
        {
            return;
        }

        poolManager.QueueReturn(this, obj);
    }

    public void CompleteReturn(GameObject obj)
    {
        pendingObjects.Remove(obj);

        if (obj == null || !pooledObjects.Add(obj))
        {
            return;
        }

        obj.transform.SetParent(poolGameObject.transform);
        objectStack.Push(obj);
    }
}
