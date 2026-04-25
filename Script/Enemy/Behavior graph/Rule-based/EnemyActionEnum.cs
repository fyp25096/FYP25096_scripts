using System;
using Unity.Behavior;

[BlackboardEnum]
public enum EnemyActionEnum
{
    NormalMeleeAttack,
	HeavyMeleeAttack,
	RangedAttack,
	KeepDistance,
	Fallback,
	Reposition
}
