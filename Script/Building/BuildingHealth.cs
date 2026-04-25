using UnityEngine;

public class BuildingHealth : MonoBehaviour, IDamageable
{
    [SerializeField] private Building_ScriptableObject building;

    public int currentHP;
    [SerializeField] private float timeToDecay;

    private GridManager gridManagerInstance;

    void Start()
    {
        currentHP = building.hp;
        timeToDecay = building.timeToDecay;
        gridManagerInstance = GridManager.Instance;
    }

    void Update()
    {
        if (timeToDecay > 0)
        {
            timeToDecay -= Time.deltaTime;
        }
        else
        {
            OnDeath();
        }
    }

    public void TakeDamage(int damage, Vector2 damageSourcePos, float force)
    {
        currentHP -= damage;
        if (currentHP <= 0)
        {
            OnDeath();
        }
    }

    public void OnDeath()
    {
        Destroy(gameObject);

        Vector2 buildingWorldPos = transform.position;

        float cellSize = gridManagerInstance.cellSize;
        
        Vector2 bottomLeftWorldPos = buildingWorldPos - new Vector2(
            (building.width * cellSize) / 2f,
            (building.height * cellSize) / 2f
        );

        float offset = 0.1f;
        bottomLeftWorldPos += new Vector2(offset, offset);

        Vector2Int bottomLeftGridPos = gridManagerInstance.WorldToGridPos(bottomLeftWorldPos);

        gridManagerInstance.RebuildGrid(bottomLeftGridPos, building.width, building.height);
    }
}
