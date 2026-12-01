using UnityEngine;

public class CameraShake 
{
    private Camera cam;

    Vector3 orginTransform;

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
            orginTransform = cam.transform.localPosition;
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
                cam.transform.localPosition = orginTransform;
                float xOffset = UnityEngine.Random.Range(-0.5f, 0.5f);
                float yOffset = UnityEngine.Random.Range(-0.5f, 0.5f);
                cam.transform.localPosition += new Vector3(xOffset * power, yOffset * power, 0);
                updateIntervalTimer = 0;
            }
            updateIntervalTimer += deltaTime;
            time -= deltaTime;
        }
        else if(time < 0 && isShaking)
        {
            //stop shaking
            cam.transform.localPosition = orginTransform;
            power = 0;
            time = 0;
            isShaking = false;
        }
    }
}
