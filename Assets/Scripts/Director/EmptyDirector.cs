
using System.Collections.Generic;
using UnityEngine;

namespace ZombieFPS.Director
{
    public class EmptyDirector : MonoBehaviour, IAIDirector
    {
        [Header("Utility Actions")]
        [SerializeField] private List<UtilityAction> _actions;

        public Dictionary<string, float> Context = new();
        
        [Header("Action Cooldowns")]
        [SerializeField] private float _playerCooldown;
        [SerializeField] private float _enemyCooldown;
        [SerializeField] private float _bonusCooldown;
        
        private float _playerTimer;
        private float _enemyTimer;
        private float _bonusTimer;
        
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
            _playerTimer = Mathf.Max(0f, _playerTimer - deltaTime);
            _enemyTimer = Mathf.Max(0, _enemyTimer - deltaTime);
            _bonusTimer = Mathf.Max(0f, _bonusTimer - deltaTime);

            // permet d'augmenter la vitesse des ennemis au fur et a mesure du temps 
            // vitesse normal
            if (context.GameTime < 120f)
            {
                actions.SetEnemySpeedMultiplier(1);
                Debug.Log("difficulté normale : vitesse x1");
            }
            // vitesse * 1.1 au bout de 4 min
            else if (context.GameTime > 240f)
            {
                actions.SetEnemySpeedMultiplier(1.1f);
                Debug.Log("difficulté normale : vitesse x1.1");
            }
            // vitesse * 1.2 après 4 min de jeu
            else
            {
                actions.SetEnemySpeedMultiplier(1.2f);
                Debug.Log("difficulté normale : vitesse x1.2");
            }
            
            // Infos du joueur
            Context["Health"] = context.Player.HealthRatio;
            Context["Ammo"] = context.Player.AmmoRatio;
            Context["Speed"] = context.Player.Speed;
            Context["Grenades"] = context.Player.MaxGrenades > 0 ? (float)context.Player.Grenades / context.Player.MaxGrenades : 0f;

            // Infos des ennemis
            Context["EnemyCount"] = context.MaxAliveEnemies > 0 ? (float)context.CountEnemies() / context.MaxAliveEnemies : 0f;
            Context["AlertedEnemies"] = context.MaxAliveEnemies > 0 ? (float)context.CountAlertedEnemies() / context.MaxAliveEnemies : 0f;

            // Infos des bonus
            Context["PickupCount"] = context.MaxPickups > 0 ? (float)context.Pickups.Count / context.MaxPickups : 0f;

            UtilityAction bestAction = ChooseAction();

            if (bestAction != null)
            {
                // Action Player
                if (bestAction.Name == "Player")
                {
                    bool result = actions.SupplyDrop();

                    if (result)
                    {
                        if (context.Player.HealthRatio < 0.3f)
                        {
                            _playerTimer = _playerCooldown * 0.5f;
                        }
                        else
                        {
                            _playerTimer = _playerCooldown;
                        }
                    }
                }

                // Action Enemy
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

                        EnemyType enemyType = EnemyType.Common;

                        if (context.Player.HealthRatio > 0.8f)
                        {
                            if (Context["EnemyCount"] >= 0.3f)
                            {
                                enemyType = EnemyType.Tank;
                            }
                            else
                            {
                                enemyType = EnemyType.Runner;
                            }
                        }
                        else if (context.Player.HealthRatio >= 0.4f)
                        {
                            enemyType = EnemyType.Common;
                        }
                        else if (context.Player.HealthRatio >= 0.2f)
                        {
                            enemyType = EnemyType.Bloater;
                        }
                        
                        bool result = actions.SpawnEnemy(enemyType, spawnPoint);

                       if (result)
                       {
                           if (Context["EnemyCount"] < 0.3f)
                           {
                               _enemyTimer = _enemyCooldown * 0.5f;
                           }
                           else if (Context["EnemyCount"] > 0.7f)
                           {
                               _enemyTimer = _enemyCooldown * 2;
                           }
                           else
                           {
                               _enemyTimer = _enemyCooldown;
                           }
                       }
                    }
                }

                // Action Bonus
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

                        // Vérifie les armes qui manquent au joueur
                        if (!context.Player.HasWeapon(WeaponType.Shotgun))
                        {
                            pickupType = PickupType.Shotgun;
                        }
                        else if (!context.Player.HasWeapon(WeaponType.Rifle))
                        {
                            pickupType = PickupType.Rifle;
                        }
                        else
                        {
                            // Compare les ressources
                            float lowestResource = Context["Health"];

                            if (Context["Ammo"] < lowestResource)
                            {
                                lowestResource = Context["Ammo"];
                                pickupType = PickupType.Ammo;
                            }

                            if (Context["Grenades"] < lowestResource)
                            {
                                pickupType = PickupType.Grenade;
                            }
                        }

                        bool result = actions.SpawnPickup(pickupType, spawnPoint);
                        
                        if (result)
                            _bonusTimer = _bonusCooldown;
                    }
                }
            }
        }

        private UtilityAction ChooseAction()
        {
            // Sélection de la meilleure action
            UtilityAction bestAction = null;
            float bestScore = -1f;

            foreach (UtilityAction utilityAction in _actions)
            {
                if (utilityAction == null)
                    continue;
                if  (utilityAction.Name == "Player" && _playerTimer > 0f)
                    continue;
                if  (utilityAction.Name == "Enemy" && _enemyTimer  > 0f)
                    continue;
                if  (utilityAction.Name == "Bonus" && _bonusTimer  > 0f)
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
