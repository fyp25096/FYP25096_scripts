using UnityEngine;

[CreateAssetMenu(fileName = "Building_ScriptableObject", menuName = "Scriptable Objects/Building_ScriptableObject")]
public class Building_ScriptableObject : ScriptableObject
{
    public GameObject buildingPrefab;
    public int width;
    public int height;
    public float timeToDecay;
    public int hp;
    public string buildingName;
}
