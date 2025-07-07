using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GameButtonUI
{
    public Sprite ButtonImage;
    public Sprite OnButtonImage;
    public string ButtonName;
    public GameButtonUI(Sprite buttonImage,Sprite onButtonImage, string buttonName)
    {
        this.ButtonImage = buttonImage;
        this.OnButtonImage = onButtonImage;
        this.ButtonName = buttonName;
    }
}
