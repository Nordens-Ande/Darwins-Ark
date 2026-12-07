using Assets.Enums.GameTransitions;
using Assets.Scripts.Events.Data;
using System;
using UnityEngine;

namespace Assets.Scripts.Managers
{
    public class GameManager : SingletonManager<GameManager>
    {
        [SerializeField, ReadOnly] private GameState currentState = GameState.Playing;
        [SerializeField, ReadOnly] private GameMode currentMode = GameMode.Game;
        [SerializeField, ReadOnly] private GameMode previousMode = GameMode.Game;
        public GameState CurrentState => currentState;
        public GameMode CurrentMode => currentMode;
        public GameMode PreviousMode
        {
            get => previousMode;
            set => previousMode = value;
        }

        public event Action<GameStateChangedData> OnGameStateChanged;
        public event Action<GameModeChangedData> OnGameModeChanged;


        public bool ChangeState(GameObject source, GameState newState)
        {
            if (currentState == newState)
            {
                Debug.LogWarning($"{source.name} attempted to change GameState to the same current one, {newState.ToString()}.\nIs the transition working properly?");
                return false;
            }

            GameState previousState = currentState;
            currentState = newState;

            OnGameStateChanged?.Invoke(new GameStateChangedData(source, previousState, newState));
            Debug.Log($"GameState has been changed by {source.name} to {newState.ToString()}");

            return true;
        }

        public bool ChangeMode(GameObject source, GameMode newMode)
        {
            if (currentMode == newMode)
            {
                Debug.LogWarning($"{source.name} attempted to change GameMode to the same current one, {newMode.ToString()}.\nIs the transition working properly?");
                return false;
            }

            previousMode = currentMode;
            currentMode = newMode;

            OnGameModeChanged?.Invoke(new GameModeChangedData(source, previousMode, newMode));
            Debug.Log($"GameMode has been changed by {source.name} to {newMode.ToString()}");

            return true;
        }
    }
}

