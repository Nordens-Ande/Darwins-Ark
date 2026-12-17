using UnityEngine;

public class AnimalLeaveEventData
{
    private AnimalAI animal;

    public AnimalAI Animal => animal;

    public AnimalLeaveEventData(AnimalAI animal)
    {
        this.animal = animal;
    }
}
