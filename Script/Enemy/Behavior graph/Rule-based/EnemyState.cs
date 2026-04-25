using System;
using Unity.Behavior;

[BlackboardEnum]
public enum EnemyState
{
    Patrol,
	Search,
	Aggressive,
	Defensive,
	Panic,
	Damaged
}
