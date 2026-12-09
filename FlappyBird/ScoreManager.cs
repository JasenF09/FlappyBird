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
            var pipes = _pipeManager.GetPipes();
            if (pipes.Count == 0)
            {
                return;
            }

            Pipe oldest = pipes[0];

            if (!oldest.Scored && oldest.X + 40 < bird.Position.X)
            {
                oldest.Scored = true;
                AddScore();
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
