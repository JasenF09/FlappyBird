using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;


namespace FlappyBird
{
    internal class SoundManager
    {
        public void PlayBirdDeathSound(bool birdDeath, SoundEffect die)
        {
            if (birdDeath)
            {
                die.Play();
            }
        }

        public void PlayBirdFlapSound(bool birdJump, SoundEffect flap)
        {
            if (birdJump)
            {
                flap.Play();
            }
        }
    }
}