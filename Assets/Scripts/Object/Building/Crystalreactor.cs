using UnityEngine;

public class Crystalreactor : Bioreactor
{
   
    protected override void DisplayUI()
    {
        UIController.Instance.DisplayCrystalReactorScreen(this);
    }
}
