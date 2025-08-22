using UnityEngine;

class GeoManager : MonoBehaviour
{
    public double latitude;
    public double longitude;

    public delegate void LocationChangedHandler(double latitude, double longitude);
    public event LocationChangedHandler OnLocationChanged;

    void Start()
    {
        if (Input.location.isEnabledByUser)
        {
            Input.location.Start();
        }
        else
        {
            latitude = 52.219239018564394;
            longitude = 0.27782193427733726;
            Debug.Log("using default location");
            OnLocationChanged?.Invoke(latitude, longitude);
        }

        InvokeRepeating(nameof(UpdateLocation), 0, 5f);
    }

    // temp
    void Update()
    {
        double speed = 0.001;
        bool changed = false;
        if (Input.GetKeyDown(KeyCode.W))
        {
            latitude += speed;
            changed = true;
        }
        if (Input.GetKeyDown(KeyCode.S))
        {
            latitude -= speed;
            changed = true;
        }
        if (Input.GetKeyDown(KeyCode.A))
        {
            longitude -= speed;
            changed = true;
        }
        if (Input.GetKeyDown(KeyCode.D))
        {
            longitude += speed;
            changed = true;
        }
        if (changed)
        {
            OnLocationChanged?.Invoke(latitude, longitude);
        }
    }

    void UpdateLocation()
    {
        if (Input.location.status == LocationServiceStatus.Running)
        {
            double newLatitude = Input.location.lastData.latitude;
            double newLongitude = Input.location.lastData.longitude;

            if (newLatitude != latitude || newLongitude != longitude)
            {
                latitude = newLatitude;
                longitude = newLongitude;
                OnLocationChanged?.Invoke(latitude, longitude);
            }
        }
    }
}