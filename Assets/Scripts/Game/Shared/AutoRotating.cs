using UnityEngine;

public class AutoRotating : MonoBehaviour
{
    [System.Serializable]
    public enum RotationAxis
    {
        X,
        Y,
        Z
    }

    [SerializeField] private RotationAxis rotationAxis = RotationAxis.Y;
    [SerializeField] private bool useUnscaledTime = false;
    [SerializeField, Min(0f)] private float speedUpDuration = 0.25f;
    [SerializeField, Min(0f)] private float slowDownDuration = 0.25f;
    [SerializeField] private float rotationSpeed = 45f; // Độ/giây
    [SerializeField] private bool clockwise = true; // true = thuận chiều, false = ngược chiều

    private float currentRotationSpeed;
    private bool isRotating = true;

    // Update is called once per frame
    void Update()
    {
        RotateObject();
    }

    void RotateObject()
    {
        Vector3 rotationVector = Vector3.zero;

        switch (rotationAxis)
        {
            case RotationAxis.X:
                rotationVector = new Vector3(1, 0, 0);
                break;
            case RotationAxis.Y:
                rotationVector = new Vector3(0, 1, 0);
                break;
            case RotationAxis.Z:
                rotationVector = new Vector3(0, 0, 1);
                break;
        }

        float deltaTime = useUnscaledTime || transform is RectTransform
            ? Time.unscaledDeltaTime
            : Time.deltaTime;
        float targetSpeed = isRotating ? Mathf.Abs(rotationSpeed) : 0f;
        float transitionDuration = isRotating ? speedUpDuration : slowDownDuration;
        float speedChangeRate = transitionDuration <= 0f
            ? float.PositiveInfinity
            : Mathf.Abs(rotationSpeed) / transitionDuration;
        currentRotationSpeed = Mathf.MoveTowards(
            currentRotationSpeed,
            targetSpeed,
            speedChangeRate * deltaTime
        );

        if (currentRotationSpeed <= Mathf.Epsilon)
        {
            currentRotationSpeed = 0f;

            if (!isRotating)
            {
                enabled = false;
            }

            return;
        }

        float rotation = currentRotationSpeed * (clockwise ? 1 : -1) * deltaTime;
        transform.Rotate(rotationVector * rotation);
    }

    public void StopRotating()
    {
        isRotating = false;
        enabled = true;
    }

    public void ResumeRotating()
    {
        isRotating = true;
        enabled = true;
    }

    public void SetRotationAxis(RotationAxis axis)
    {
        rotationAxis = axis;
    }

    public void SetRotationSpeed(float speed)
    {
        rotationSpeed = Mathf.Abs(speed);
        currentRotationSpeed = Mathf.Min(currentRotationSpeed, rotationSpeed);
    }

    public void SetClockwise(bool isClockwise)
    {
        clockwise = isClockwise;
    }
}
