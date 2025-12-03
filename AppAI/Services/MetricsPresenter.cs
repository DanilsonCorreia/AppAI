using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AppAI.Services
{
    public class MetricsPresenter
    {
        public void DisplayEvaluationResults(ModelEvaluationResult results)
        {
            Console.WriteLine($"\n📊 RESULTADOS DA AVALIAÇÃO DO MODELO");
            Console.WriteLine("=" + new string('=', 60));

            // 🔹 Métricas de Regressão
            Console.WriteLine("\n🎯 MÉTRICAS DE REGRESSÃO (Previsão de Ratings):");
            Console.WriteLine($"   • MAE (Mean Absolute Error):  {results.MAE:F4}");
            Console.WriteLine($"   • RMSE (Root Mean Square Error): {results.RMSE:F4}");
            Console.WriteLine($"   • R² Score: {results.RSquared:F4}");

            // 🔹 Métricas de Ranking
            Console.WriteLine("\n🏆 MÉTRICAS DE RANKING (Sistema de Recomendação):");
            Console.WriteLine($"   • Precision@10: {results.Precision:F4}");
            Console.WriteLine($"   • Recall@10:    {results.Recall:F4}");
            Console.WriteLine($"   • F1-Score:     {results.F1Score:F4}");
            Console.WriteLine($"   • Hit Rate:     {results.HitRate:F4}");
            Console.WriteLine($"   • NDCG@10:      {results.NDCG:F4}");

            // 🔹 Métricas Adicionais
            Console.WriteLine("\n📈 MÉTRICAS ADICIONAIS:");
            foreach (var metric in results.AdditionalMetrics)
            {
                Console.WriteLine($"   • {metric.Key}: {metric.Value:F4}");
            }

            // 🔹 Interpretação
            Console.WriteLine("\n💡 INTERPRETAÇÃO:");
            DisplayInterpretation(results);
        }

        private void DisplayInterpretation(ModelEvaluationResult results)
        {
            // Interpretação do RMSE
            string rmseInterpretation = results.RMSE switch
            {
                < 0.5 => "Excelente - Erro muito baixo",
                < 1.0 => "Bom - Erro aceitável",
                < 1.5 => "Regular - Erro moderado",
                _ => "Ruim - Erro alto"
            };
            Console.WriteLine($"   • RMSE: {rmseInterpretation}");

            // Interpretação do R²
            string r2Interpretation = results.RSquared switch
            {
                > 0.8 => "Excelente - Modelo muito explicativo",
                > 0.6 => "Bom - Modelo razoavelmente explicativo",
                > 0.4 => "Regular - Modelo pouco explicativo",
                _ => "Ruim - Modelo não explicativo"
            };
            Console.WriteLine($"   • R²: {r2Interpretation}");

            // Interpretação da Precision
            string precisionInterpretation = results.Precision switch
            {
                > 0.7 => "Excelente - Recomendações muito precisas",
                > 0.5 => "Bom - Recomendações precisas",
                > 0.3 => "Regular - Recomendações aceitáveis",
                _ => "Ruim - Recomendações imprecisas"
            };
            Console.WriteLine($"   • Precision: {precisionInterpretation}");

            // Interpretação do Hit Rate
            string hitRateInterpretation = results.HitRate switch
            {
                > 0.8 => "Excelente - Acerta frequentemente",
                > 0.6 => "Bom - Acerta regularmente",
                > 0.4 => "Regular - Acerta ocasionalmente",
                _ => "Ruim - Raramente acerta"
            };
            Console.WriteLine($"   • Hit Rate: {hitRateInterpretation}");
        }

        public void DisplayModelComparison(List<ModelEvaluationResult> results, List<string> modelNames)
        {
            Console.WriteLine($"\n📋 COMPARAÇÃO DE MODELOS");
            Console.WriteLine("=" + new string('=', 70));

            Console.WriteLine("Modelo           | RMSE    | MAE     | R²      | Precision | Recall  | F1-Score | Hit Rate");
            Console.WriteLine("-----------------|---------|---------|---------|-----------|---------|----------|----------");

            for (int i = 0; i < results.Count; i++)
            {
                var result = results[i];
                var name = modelNames[i].PadRight(15);
                Console.WriteLine($"{name} | {result.RMSE:F4} | {result.MAE:F4} | {result.RSquared:F4} | {result.Precision:F4}   | {result.Recall:F4} | {result.F1Score:F4}   | {result.HitRate:F4}");
            }
        }
    }
}
