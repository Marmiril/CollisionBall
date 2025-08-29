using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

// Archivo Collision/Core/Vec2.cs

namespace Collision.Core
{
    /// <summary>
    /// Vec2 representa un par de coordenadas (x, y).
    /// Su uso es para desplazamientos y posiciones en el canvas.
    /// </summary>

    public struct Vec2
    {
        // Dos propiedades de sólo lectura.
        public double X { get; }
        public double Y { get; }

        // El constructor: para crear nuevos Vec2 pasando a X e Y.
        public Vec2(double x, double y)
        {
            X = x;
            Y = y;
        }

        public override string ToString() => $"({X:0.###}, {Y:0.###})";

        // Suma de vectores: para conocer la posición de la bola en el canvas pues habrá que sumar la posición inicial más la que se ha movido.
        public static Vec2 operator +(Vec2 a, Vec2 b)
        {
            return new Vec2(a.X + b.X, a.Y + b.Y);
        }

        // Recta de vectores.
        public static Vec2 operator -(Vec2 a, Vec2 b)
        {
            return new Vec2(a.X - b.X, a.Y - b.Y);
        }

        // Longitud (módulo) del vector: distancia desde (0, 0) hasta (X, Y).
        public double Length
        {
            get
            {
                // Pitágoras: √(X^2 + Y^2)
                return Math.Sqrt(X * X + Y * Y);
            }
        }
    }
}
