// Copyright 2010-2025 Google LLC
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
//
//     http://www.apache.org/licenses/LICENSE-2.0
//
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.

using System;
using System.Collections.Generic;

namespace Google.OrTools.MathOpt
{
    public sealed class LinearExpr
    {
        internal LinearExpr(Dictionary<Variable, double> coefficients, double offset)
        {
            Coefficients = coefficients;
            Offset = offset;
        }

        internal Dictionary<Variable, double> Coefficients { get; }

        public double Offset { get; }

        public static implicit operator LinearExpr(double constant)
        {
            return new LinearExpr(new Dictionary<Variable, double>(), constant);
        }

        internal static LinearExpr FromVariable(Variable variable, double coefficient = 1.0)
        {
            return new LinearExpr(new Dictionary<Variable, double> { [variable] = coefficient }, 0.0);
        }

        public static LinearExpr operator +(LinearExpr left, LinearExpr right)
        {
            var result = new Dictionary<Variable, double>(left.Coefficients);
            foreach (var pair in right.Coefficients)
            {
                if (result.TryGetValue(pair.Key, out var existing))
                {
                    result[pair.Key] = existing + pair.Value;
                }
                else
                {
                    result[pair.Key] = pair.Value;
                }
            }
            return new LinearExpr(result, left.Offset + right.Offset);
        }

        public static LinearExpr operator -(LinearExpr left, LinearExpr right)
        {
            return left + (-right);
        }

        public static LinearExpr operator -(LinearExpr expr)
        {
            var result = new Dictionary<Variable, double>(expr.Coefficients.Count);
            foreach (var pair in expr.Coefficients)
            {
                result[pair.Key] = -pair.Value;
            }
            return new LinearExpr(result, -expr.Offset);
        }

        public static LinearExpr operator *(LinearExpr expr, double multiplier)
        {
            var result = new Dictionary<Variable, double>(expr.Coefficients.Count);
            foreach (var pair in expr.Coefficients)
            {
                result[pair.Key] = pair.Value * multiplier;
            }
            return new LinearExpr(result, expr.Offset * multiplier);
        }

        public static LinearExpr operator *(double multiplier, LinearExpr expr)
        {
            return expr * multiplier;
        }

        public static BoundedLinearExpression operator <=(LinearExpr expr, double upperBound)
        {
            return new BoundedLinearExpression(expr, double.NegativeInfinity, upperBound);
        }

        public static BoundedLinearExpression operator <=(LinearExpr left, LinearExpr right)
        {
            return new BoundedLinearExpression(left - right, double.NegativeInfinity, 0.0);
        }

        public static BoundedLinearExpression operator >=(LinearExpr expr, double lowerBound)
        {
            return new BoundedLinearExpression(expr, lowerBound, double.PositiveInfinity);
        }

        public static BoundedLinearExpression operator >=(LinearExpr left, LinearExpr right)
        {
            return new BoundedLinearExpression(left - right, 0.0, double.PositiveInfinity);
        }

        public static BoundedLinearExpression operator ==(LinearExpr expr, double value)
        {
            return new BoundedLinearExpression(expr, value, value);
        }

        public static BoundedLinearExpression operator ==(LinearExpr left, LinearExpr right)
        {
            return new BoundedLinearExpression(left - right, 0.0, 0.0);
        }

        public static BoundedLinearExpression operator ==(double value, LinearExpr expr)
        {
            return new BoundedLinearExpression(expr, value, value);
        }

        public static BoundedLinearExpression operator !=(LinearExpr expr, double value)
        {
            throw new NotSupportedException("Use ==, <=, or >= to create MathOpt constraints.");
        }

        public static BoundedLinearExpression operator !=(double value, LinearExpr expr)
        {
            throw new NotSupportedException("Use ==, <=, or >= to create MathOpt constraints.");
        }

        public static BoundedLinearExpression operator !=(LinearExpr left, LinearExpr right)
        {
            throw new NotSupportedException("Use ==, <=, or >= to create MathOpt constraints.");
        }

        public override bool Equals(object obj)
        {
            return ReferenceEquals(this, obj);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(Coefficients.Count, Offset);
        }
    }
}
