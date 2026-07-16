using System.Collections.Generic;
using UnityEngine;

public class PoolManager : MonoBehaviour
{
    public static PoolManager Instance;
    private readonly Dictionary<GameObject, Pool> poolDictionary = new Dictionary<GameObject, Pool>();
    private readonly Queue<PendingReturn> pendingReturns = new Queue<PendingReturn>();
    private GameObject tempObject;

    private readonly struct PendingReturn
    {
        public readonly Pool Pool;
        public readonly GameObject Object;

        public PendingReturn(Pool pool, GameObject obj)
        {
            Pool = pool;
            Object = obj;
        }
    }

    private void Awake()
    {
        if (Instance == null){
            Instance = this;
            DontDestroyOnLoad(gameObject);

        } else {
            Destroy(gameObject);
        }
    }

    private void LateUpdate()
    {
        int returnCount = pendingReturns.Count;
        for (int i = 0; i < returnCount; i++)
        {
            PendingReturn pendingReturn = pendingReturns.Dequeue();
            pendingReturn.Pool.CompleteReturn(pendingReturn.Object);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void QueueReturn(Pool pool, GameObject obj)
    {
        if (pool == null || obj == null)
        {
            return;
        }

        pendingReturns.Enqueue(new PendingReturn(pool, obj));
    }

    public GameObject Get(GameObject obj)
    {
        if (poolDictionary.ContainsKey(obj) == false)
        {
            poolDictionary.Add(obj, new Pool(obj, this));
        }
        return poolDictionary[obj].Get();
    }

    public GameObject Get(GameObject obj, Vector3 position)
    {
        tempObject = Get(obj);
        tempObject.transform.position = position;
        return tempObject;
    }

}
