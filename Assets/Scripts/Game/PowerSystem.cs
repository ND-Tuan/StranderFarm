using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class PowerSystem
{
    [SerializeField, Min(0f)] private float basePowerGenerationRate = 100f;
    [SerializeField, Min(0f)] private float currentPower;
    [SerializeField, Min(0f)] private float maxPower = 10000000000f;
    [SerializeField, Range(0.001f, 1f)] private float restartBatteryRatio = 0.05f;

    private readonly Dictionary<IPowerGenerator, bool> generators = new();
    private readonly Dictionary<IPowerConsumer, bool> consumers = new();
    private float activePowerConsumptionRate;
    private bool gridOnline = true;

    public float CurrentPower => currentPower;
    public float MaxPower => maxPower;
    public float PowerGenerationRate => GetActiveGenerationRate();
    public float PowerConsumptionRate => GetRegisteredConsumptionRate();
    public float ActivePowerConsumptionRate => activePowerConsumptionRate;
    public bool IsPowerSystemOperational => gridOnline;

    public void Tick(float deltaTime)
    {
        RecalculatePowerState();

        // Only generation left after covering the registered load may charge
        // the battery. Offline consumers still reserve their rated demand, so
        // an undersized grid cannot slowly recharge and repeatedly restart.
        float accountedConsumptionRate = gridOnline
            ? activePowerConsumptionRate
            : PowerConsumptionRate;
        float powerDifference = PowerGenerationRate - accountedConsumptionRate;
        currentPower = Mathf.Clamp(currentPower + powerDifference * Mathf.Max(0f, deltaTime), 0f, maxPower);

        if (currentPower <= 0f && powerDifference < 0f)
        {
            gridOnline = false;
            RecalculatePowerState();
        }
    }

    public void RegisterPowerGenerator(IPowerGenerator generator)
    {
        if (generator == null)
        {
            return;
        }

        // Generators remain available while the consumer grid is offline so
        // they can recharge the battery up to the restart threshold.
        generators.TryAdd(generator, true);
        RecalculatePowerState();
    }

    public void UnregisterPowerGenerator(IPowerGenerator generator)
    {
        if (generator == null)
        {
            return;
        }

        generators.Remove(generator);
        RecalculatePowerState();
    }

    public void RegisterPowerConsumer(IPowerConsumer consumer)
    {
        if (consumer == null)
        {
            return;
        }

        consumers.TryAdd(consumer, false);
        RecalculatePowerState();
    }

    public void UnregisterPowerConsumer(IPowerConsumer consumer)
    {
        if (consumer == null)
        {
            return;
        }

        consumers.Remove(consumer);
        RecalculatePowerState();
    }

    public bool IsConsumerPowered(IPowerConsumer consumer)
    {
        return consumer != null && consumers.TryGetValue(consumer, out bool isPowered) && isPowered;
    }

    public bool IsGeneratorPowered(IPowerGenerator generator)
    {
        return generator != null && generators.TryGetValue(generator, out bool isPowered) && isPowered;
    }

    private void RecalculatePowerState()
    {
        float totalConsumptionRate = PowerConsumptionRate;
        float availableGenerationRate = GetRegisteredGenerationRate();
        bool generationCanSustainGrid = availableGenerationRate >= totalConsumptionRate;

        if (gridOnline && currentPower <= 0f && !generationCanSustainGrid)
        {
            gridOnline = false;
        }

        if (!gridOnline)
        {
            SetAllGeneratorsPowered(true);
            SetAllConsumersPowered(false);
            activePowerConsumptionRate = 0f;

            float restartPower = Mathf.Max(0f, maxPower) * Mathf.Clamp01(restartBatteryRatio);
            if (!generationCanSustainGrid && currentPower < restartPower)
            {
                return;
            }

            gridOnline = true;
        }

        SetAllGeneratorsPowered(true);
        // Stored power covers any gap between generation and consumption.
        // Keep the whole grid online until the battery is actually empty.
        activePowerConsumptionRate = totalConsumptionRate;
        SetAllConsumersPowered(true);
    }

    private void SetAllConsumersPowered(bool isPowered)
    {
        List<IPowerConsumer> consumerList = new(consumers.Keys);
        foreach (IPowerConsumer consumer in consumerList)
        {
            consumers[consumer] = isPowered;
        }
    }

    private void SetAllGeneratorsPowered(bool isPowered)
    {
        List<IPowerGenerator> generatorList = new(generators.Keys);
        foreach (IPowerGenerator generator in generatorList)
        {
            generators[generator] = isPowered;
        }
    }

    private float GetActiveGenerationRate()
    {
        float generationRate = Mathf.Max(0f, basePowerGenerationRate);

        foreach (KeyValuePair<IPowerGenerator, bool> generator in generators)
        {
            if (generator.Value)
            {
                generationRate += Mathf.Max(0f, generator.Key.PowerGenerationRate);
            }
        }

        return generationRate;
    }

    private float GetRegisteredGenerationRate()
    {
        float generationRate = Mathf.Max(0f, basePowerGenerationRate);

        foreach (IPowerGenerator generator in generators.Keys)
        {
            generationRate += Mathf.Max(0f, generator.PowerGenerationRate);
        }

        return generationRate;
    }

    private float GetRegisteredConsumptionRate()
    {
        float consumptionRate = 0f;

        foreach (IPowerConsumer consumer in consumers.Keys)
        {
            consumptionRate += Mathf.Max(0f, consumer.PowerConsumptionRate);
        }

        return consumptionRate;
    }
}
