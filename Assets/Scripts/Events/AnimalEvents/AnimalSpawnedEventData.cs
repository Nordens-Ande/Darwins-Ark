using UnityEngine;

public class AnimalSpawnedEventData
{
    private AnimalAI animal;

    public AnimalAI Animal => animal;

    public AnimalSpawnedEventData(AnimalAI animal)
    {
        this.animal = animal;
    }
}
