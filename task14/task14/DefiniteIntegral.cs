using System;
using System.Threading;

namespace task14;

public class DefiniteIntegral
{
    private static long _globalTotalBits;

    public static double Solve(double a, double b, Func<double, double> function, double step, int threadsNumber)
    {
        if (threadsNumber <= 0) throw new ArgumentException("Количество потоков должно быть больше нуля.");

        Interlocked.Exchange(ref _globalTotalBits, 0);

        using var barrier = new Barrier(threadsNumber + 1);

        double totalLength = b - a;
        double segmentLength = totalLength / threadsNumber;

        Thread[] threads = new Thread[threadsNumber];

        for (int i = 0; i < threadsNumber; i++)
        {
            int threadIndex = i;
            threads[i] = new Thread(() =>
            {
                double localA = a + threadIndex * segmentLength;
                double localB = (threadIndex == threadsNumber - 1) ? b : localA + segmentLength;

                double localSum = 0.0;
                double currentX = localA;

                while (currentX < localB)
                {
                    double nextX = currentX + step;
                    if (nextX > localB) nextX = localB;

                    double currentStep = nextX - currentX;
                    localSum += (currentStep / 2.0) * (function(currentX) + function(nextX));

                    currentX = nextX;
                }

                AddToGlobalTotal(localSum);

                barrier.SignalAndWait();
            });

            threads[i].Start();
        }

        barrier.SignalAndWait();

        return BitConverter.Int64BitsToDouble(Interlocked.Read(ref _globalTotalBits));
    }

    private static void AddToGlobalTotal(double value)
    {
        long initialBits, updatedBits;
        do
        {
            initialBits = _globalTotalBits;
            double currentSum = BitConverter.Int64BitsToDouble(initialBits) + value;
            updatedBits = BitConverter.DoubleToInt64Bits(currentSum);
        }
        while (Interlocked.CompareExchange(ref _globalTotalBits, updatedBits, initialBits) != initialBits);
    }
}
