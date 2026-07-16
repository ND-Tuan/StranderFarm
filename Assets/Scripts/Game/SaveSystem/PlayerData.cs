using UnityEngine;

[System.Serializable]
public class PlayerData
{
    public float Health = 100f;
    public float Hunger = 100f;
    public float MusicVolume = 1f;
    public float SFXVolume = 1f;
    public bool IsRoverRadarUpgraded;

    public float PosX;
    public float PosY;
    public float PosZ;
    public float RotX;
    public float RotY;
    public float RotZ;
    public float RotW = 1f;
    public bool HasSavedTransform;

    public Vector3 GetPosition()
    {
        return new Vector3(PosX, PosY, PosZ);
    }

    public Quaternion GetRotation()
    {
        return new Quaternion(RotX, RotY, RotZ, RotW);
    }

    public void SetTransform(Vector3 position, Quaternion rotation)
    {
        PosX = position.x;
        PosY = position.y;
        PosZ = position.z;
        RotX = rotation.x;
        RotY = rotation.y;
        RotZ = rotation.z;
        RotW = rotation.w;
        HasSavedTransform = true;
    }
}
