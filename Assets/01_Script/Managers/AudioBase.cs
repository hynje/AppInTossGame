using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 사용법:
/// Addresses와 동일하게 PlaySFX, PlayBGM의 인자에 사용하면 됩니다.
/// 새 Audio를 AudioManager에 추가한 후,
/// 카테고리에 맞게 변수를 작성하고 해당 파일명을 문자열로 작성해주시면 됩니다.
/// List로 관리되는 영역은 연속재생되는 사운드의 자연스러움을 위해 같은 용도의 사운드를 여러개 넣은 경우입니다.(ex. 발소리)
/// 그렇게 쓰일 목적의 사운드들은 그렇게 추가해서 관리하면 됩니다.
/// </summary>
/// 
public class AudioBase
{
    public static class BGM
    {
        public const string Main = "Kevin MacLeod - Itty Bitty 8 Bit NO COPYRIGHT 8-bit Music";
    }

    public static class SFX
    {
        public static class Player
        {
            public const string Jump = "jump";
            public const string Collision = "collision";
            public const string Crawk = "crawk";
            public const string Meow = "meow";
            public const string Armadillo = "armadillo";
            public const string Spider = "spider";
            public const string Death = "DeathSound";
        }

        public static class UI
        {
            public const string Click1 = "ButtonClick1";
            public const string Click2 = "ButtonClick2";
            public const string Coin = "coin";
            public const string Coins = "coins";
        }
        
    }
}
