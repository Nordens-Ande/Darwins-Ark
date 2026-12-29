using UnityEngine;

public class CameraShake 
{
    private Camera cam;

    private Vector3 currentOffset = Vector3.zero;

    private float power;
    private float time;

    private bool isShaking = false;

    private float updateInterval = 0.01f;
    private float updateIntervalTimer = 0;

    public CameraShake(Camera cam)
    {
        this.cam = cam;
    }

    public void CreateCameraShake(float time, float power)
    {
        if(power > this.power)
        {
            this.power = power;
            this.time = time;
            isShaking = true;
        }
    }

    public void Update(float deltaTime)
    {
        if(time > 0 && isShaking)
        {
            if(updateInterval <= updateIntervalTimer)
            {
                float xOffset = UnityEngine.Random.Range(-0.5f, 0.5f) * power;
                float yOffset = UnityEngine.Random.Range(-0.5f, 0.5f) * power;
                Vector3 newOffset = new Vector3(xOffset, yOffset, 0);
                cam.transform.localPosition += newOffset - currentOffset;
                currentOffset = newOffset;
                updateIntervalTimer = 0;
            }
            updateIntervalTimer += deltaTime;
            time -= deltaTime;
        }
        else if(time < 0 && isShaking)
        {
            //stop shaking
            power = 0;
            time = 0;
            isShaking = false;
        }
    }
}
