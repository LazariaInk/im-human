using System;
using UnityEngine;

namespace ImHuman.Presentation
{
    [Serializable]
    public struct AvatarAppearance
    {
        public int head, skin, hair, eyes;
        public bool useSunbox;
        public int miniSkin, miniHair, miniFace, miniGlasses, miniHat, miniMask, miniHairColor;
        // Face kit choices: 0 = automatic (derived from the rest of the appearance), k = catalog entry k - 1.
        public int miniEyes, miniIris, miniBrows, miniLips;
        public float eyeSize, nose, mouth;

        internal static AvatarAppearance DefaultMini => new AvatarAppearance { hair = 1, miniHair = 3, miniSkin = 1 };

        internal static int NormalizeMiniHat(int hat) => hat is 1 or 3 or 4 or 5 ? hat : 0;

        internal static int NormalizeMiniHair(int head, int hair)
        {
            if (hair == 5) hair = 4;
            if (head == 1) return hair is 1 or 2 or 3 ? hair : 1;
            return hair is 0 or 3 or 4 ? hair : 0;
        }

        public static AvatarAppearance Load()
        {
            try
            {
                return JsonUtility.FromJson<AvatarAppearance>(PlayerPrefs.GetString("Ship.AvatarAppearance", "{\"hair\":1,\"miniHair\":3,\"miniSkin\":1}"));
            }
            catch (ArgumentException) { return DefaultMini; }
        }

        public void Save()
        {
            PlayerPrefs.SetString("Ship.AvatarAppearance", JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }
    }

    public sealed class AvatarPortraitAssets : ScriptableObject
    {
        public GameObject male, female;
    }
}
