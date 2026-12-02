using System;
using System.Collections.Generic;
using System.IO.Pipelines;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static System.Runtime.InteropServices.JavaScript.JSType;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace FlappyBird
{
    internal class PipeManager
    {
        private List<Pipe> _pipes = new List<Pipe>();
        private const float Spacing = 260f; // px between pipes
        private Random _random = new Random();
        // TODO: Start() : 3 pipes, spaced out off the right edge
        // TODO: Update() : move every pipe.A pipe that is off screen
        // is recycled to just behind the last pipe, new gap
        // TODO: Collides(Rectangle bird) : true if it hits any pipe
    }
}
