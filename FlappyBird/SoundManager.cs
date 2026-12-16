using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;


namespace FlappyBird
{
    internal class SoundManager
    {
        public void PlayBirdDeathSound(SoundEffect die)
        {
            die.Play();
        }

        public void PlayBirdFlapSound(SoundEffect flap)
        {
            flap.Play();
        }
    }
}
//ok