
using System.Collections.Generic;
using UnityEngine;

namespace ZombieFPS.Director
{
    public class EmptyDirector : MonoBehaviour, IAIDirector
    {
        [Header("Utility Actions")]
        [SerializeField] private List<UtilityAction> _actions;

        public Dictionary<string, float> Context = new();
        

        public void OnGameStart(DirectorContext context, DirectorActions actions)
        {
            Context.Add("Health", 0);
            Context.Add("Ammo", 0);
            Context.Add("Speed", 0);
            Context.Add("EnemyCount", 0);
            Context.Add("AlertedEnemies", 0);
            Context.Add("PickupCount", 0);
            Context.Add("Grenades", 0);
        }

        public void Tick(DirectorContext context, DirectorActions actions, float deltaTime)
        {
            // Infos du joueur
            Context["Health"] = context.Player.HealthRatio;
            Context["Ammo"] = context.Player.AmmoRatio;
            Context["Speed"] = context.Player.Speed;
            Context["Grenades"] = context.Player.MaxGrenades > 0 ? (float)context.Player.MaxGrenades / context.Player.MaxGrenades : 0;

            // Infos des ennemis
            Context["EnemyCount"] = context.MaxAliveEnemies > 0 ? (float)context.CountEnemies() / context.MaxAliveEnemies : 0f;

            Context["AlertedEnemies"] = context.MaxAliveEnemies > 0 ? (float)context.CountAlertedEnemies() / context.MaxAliveEnemies : 0f;

            // Infos des bonus
            Context["PickupCount"] = context.MaxPickups > 0 ? (float)context.Pickups.Count / context.MaxPickups : 0f;

            UtilityAction bestAction = ChooseAction();

            if (bestAction != null)
            {
                Debug.Log("Best Action: " + bestAction.Name);

                if (bestAction.Name == "Player")
                {
                    actions.SupplyDrop();
                }

                if (bestAction.Name == "Enemy")
                {
                    List<SpawnPointInfo> availablePoints = new List<SpawnPointInfo>();

                    foreach (SpawnPointInfo point in context.EnemySpawnPoints)
                    {
                        if (!point.IsVisibleToPlayer)
                            availablePoints.Add(point);
                    }

                    if (availablePoints.Count > 0)
                    {
                        int randomIndex = Random.Range(0, availablePoints.Count);
                        SpawnPointInfo spawnPoint = availablePoints[randomIndex];

                        bool spawned = actions.SpawnEnemy(EnemyType.Common, spawnPoint);
                        Debug.Log("Bonus apparu : " + spawned);
                    }
                }
            }

            if (bestAction.Name == "Bonus")
            {
                List<SpawnPointInfo> availablePoints = new List<SpawnPointInfo>();

                foreach (SpawnPointInfo point in context.PickupSpawnPoints)
                {
                    if (!point.IsOccupied && !point.IsVisibleToPlayer)
                        availablePoints.Add(point);
                }

                if (availablePoints.Count > 0)
                {
                    int randomIndex = Random.Range(0, availablePoints.Count);
                    SpawnPointInfo spawnPoint = availablePoints[randomIndex];
                    PickupType pickupType = PickupType.Health;

                    if (Context["Health"] < Context["Ammo"])
                        pickupType = PickupType.Health;
                    else
                        pickupType = PickupType.Ammo;
                    actions.SpawnPickup(pickupType, spawnPoint);
                }
            }
        }
        private UtilityAction ChooseAction()
        {
            // Sélection
            UtilityAction bestAction = null;
            float bestScore = -1f;

            foreach (UtilityAction utilityAction in _actions)
            {
                if (utilityAction == null)
                    continue;

                float score = utilityAction.Evaluate(Context);

                Debug.Log(utilityAction.Name + " : " + score);

                if (score > bestScore)
                {
                    bestScore = score;
                    bestAction = utilityAction;
                }
            }
            return bestAction;
        }
    }
}