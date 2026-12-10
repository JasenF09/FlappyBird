using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace FlappyBird
{
    internal class ScoreManager
    {
        private int _score;
        private int _highScore;
        public readonly PipeManager _pipeManager;

        public ScoreManager(PipeManager pipeManager)
        {
            _pipeManager = pipeManager;
        }

        public void UpdateScore(Bird bird)
        {
            foreach (Pipe pipe in _pipeManager.GetPipes())
            {
                if (!pipe.Scored && pipe.X + 40 < bird.Position.X)
                {
                    pipe.Scored = true;
                    AddScore();
                }
            }
        }

        public void AddScore()
        {
            _score++;

            if (_score > _highScore)
            {
                _highScore = _score;
            }
        }
        public void ResetScore()
        {
            _score = 0;
        }
        public int GetScore()
        {
            return _score;
        }
        public int GetHighScore()
        {
            return _highScore;
        }
    }
}
