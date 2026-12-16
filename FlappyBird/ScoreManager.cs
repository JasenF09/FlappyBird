using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace FlappyBird
{
    internal class ScoreManager
    {
        public string _medal;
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

        public string GetMedal()
        {
            if (_score >= 10 && _score < 20)
            {
                return "Bronze";
            }
            else if (_score >= 20 && _score < 30)
            {
                return "Silver";
            }
            else if (_score >= 30)
            {
                return "Gold";
            }
            else if (_score >= 40)
            {
                return "Platinum";
            }
            else
            {
                return "No      Medal";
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
