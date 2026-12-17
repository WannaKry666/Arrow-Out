using System;
using UnityEngine;
using UnityEngine.UI;

namespace ArrowOut.Game
{
    /// <summary>Colors of a raised block: the top face and a darker bottom edge.</summary>
    [Serializable]
    struct ToyColor
    {
        [Tooltip("Màu mặt trên")] public Color face;
        [Tooltip("Màu cạnh đáy, thường sẫm hơn mặt trên")] public Color edge;

        /// <summary>A button with its bottom edge on the root, the face being the child graphic the Button targets.</summary>
        public void Paint(Button button) => Paint((Image)button.targetGraphic, button.GetComponent<Image>());

        public void Paint(Image faceImage, Image edgeImage)
        {
            faceImage.color = face;
            edgeImage.color = edge;
        }
    }
}
