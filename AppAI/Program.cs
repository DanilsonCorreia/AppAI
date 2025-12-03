using AppAI.Services;
using Microsoft.ML;
using Microsoft.ML.Data;
using AppAI.Models;
using System;


class Program
{
    private static List<RatingData> _allRatings = new List<RatingData>();

    static void Main(string[] args)
    {
        try
        {
            // Configurações
            const string MODEL_PATH = "modeloRecomendacaoTurismo.zip";
            const string DATA_PATH = "destinationData.bin";
            const string EXCEL_PATH = "C:\\Users\\Danilson Correia\\Downloads\\archive\\training_data.xlsx";

            Dictionary<uint, string> destinationNames;
            Dictionary<uint, string> userPreferences;
            Dictionary<uint, string> destinationCountries; // ✅ NOVO
            ITransformer model;

            // 🔹 INICIALIZAR COMPONENTES DEPOIS DE CARREGAR OS DADOS
            var modelManager = new MLModelManager(MODEL_PATH);
            var metadataManager = new MetadataManager(DATA_PATH);
            var metricsPresenter = new MetricsPresenter();
            var modelEvaluator = new ModelEvaluator();

            // 🔹 VERIFICAR SE MODELO JÁ EXISTE
            if (modelManager.ModelExists())
            {
                Console.WriteLine("🚀 Modelo pré-treinado encontrado! Carregando...");

                model = modelManager.LoadModel();
                (destinationNames, userPreferences) = metadataManager.LoadMetadata();

                // ✅ CARREGAR PAÍSES DOS DESTINOS
                if (!destinationNames.Any())
                {
                    Console.WriteLine("⚠️ Metadados não encontrados. Carregando do Excel...");
                    var excelReader = new TourismExcelReader();
                    (_allRatings, destinationNames, userPreferences, destinationCountries) = excelReader.ReadExcelData(EXCEL_PATH);
                    metadataManager.SaveMetadata(destinationNames, userPreferences);
                }
                else
                {
                    // ✅ CARREGAR RATINGS E PAÍSES SE METADADOS EXISTEM
                    if (!_allRatings.Any())
                    {
                        var excelReader = new TourismExcelReader();
                        (_allRatings, _, _, destinationCountries) = excelReader.ReadExcelData(EXCEL_PATH);
                    }
                    else
                    {
                        // Se já temos ratings, precisamos obter os países também
                        var excelReader = new TourismExcelReader();
                        (_, _, _, destinationCountries) = excelReader.ReadExcelData(EXCEL_PATH);
                    }
                }
            }
            else
            {
                // 🔹 TREINAR NOVO MODELO
                Console.WriteLine("🔄 Treinando novo modelo...");
                var excelReader = new TourismExcelReader();
                (_allRatings, destinationNames, userPreferences, destinationCountries) = excelReader.ReadExcelData(EXCEL_PATH);

                model = modelManager.TrainModel(_allRatings);
                metadataManager.SaveMetadata(destinationNames, userPreferences);
            }
            // 🔹 AVALIAR DESEMPENHO DO MODELO
            // 🔹 AVALIAR MODELO (se temos dados)
            if (_allRatings.Any())
            {
                EvaluateModelPerformance(modelEvaluator, metricsPresenter, model, _allRatings);
            }


            // ✅ AGORA INICIALIZAR O RESULT PRESENTER COM OS DESTINATION NAMES
            var resultPresenter = new ResultPresenter(destinationNames);

            // 🔹 CRIAR SERVIÇO DE RECOMENDAÇÕES COM HISTÓRICO E PAÍSES
            var predictionEngine = modelManager.CreatePredictionEngine(model);
            var recommendationService = new RecommendationService(
                predictionEngine,
                destinationNames,
                userPreferences,
                _allRatings,
                destinationCountries); // ✅ PASSAR PAÍSES DOS DESTINOS

            // 🔹 PROCESSAR USUÁRIO ESPECÍFICO
            ProcessSpecificUser(recommendationService, resultPresenter);

            Console.WriteLine("\n🎉 Sistema executado com sucesso!");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Erro no sistema: {ex.Message}");
        }
    }

    static void ProcessSpecificUser(RecommendationService recommendationService, ResultPresenter resultPresenter)
    {
        Console.WriteLine("\n🎪 SISTEMA DE RECOMENDAÇÃO DE TURISMO - COM PREFERÊNCIA DE PAÍS");
        Console.WriteLine("=" + new string('=', 70));

        //// Mostrar usuários disponíveis
        //var availableUsers = recommendationService.GetAllUserIds();
        //resultPresenter.DisplayAvailableUsers(availableUsers);

        while (true)
        {
            Console.Write($"\n🔍 Digite o User ID para recomendações (ou 'sair'): ");
            string input = Console.ReadLine()?.Trim();

            if (input?.ToLower() == "sair") break;

            if (uint.TryParse(input, out uint userId))
            {
                if (recommendationService.UserExists(userId))
                {
                    try
                    {
                        // ✅ OBTER ANÁLISE DE PAÍS
                        var countryPreference = recommendationService.GetUserCountryPreference(userId);
                        resultPresenter.DisplayCountryPreferenceAnalysis(countryPreference);

                        // ✅ OBTER HISTÓRICO
                        var userHistory = recommendationService.GetUserHistory(userId);

                        // ✅ OBTER RECOMENDAÇÕES (COM PREFERÊNCIA DE PAÍS)
                        var recommendations = recommendationService.GetRecommendationsForUser(userId, 10);

                        // ✅ MOSTRAR RESULTADOS COM ANÁLISE DE PAÍS
                        resultPresenter.DisplayUserRecommendations(recommendations, countryPreference, userHistory);
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"❌ Erro ao processar usuário {userId}: {ex.Message}");
                    }
                }
                else
                {
                    resultPresenter.DisplayUserNotFound(userId);
                }
            }
            else
            {
                Console.WriteLine("❌ User ID inválido. Tente novamente.");
            }
        }
    }


    static void EvaluateModelPerformance(
        ModelEvaluator evaluator,
        MetricsPresenter presenter,
        ITransformer model,
        List<RatingData> allData)
    {
        Console.WriteLine($"\n🧪 INICIANDO AVALIAÇÃO DO MODELO...");

        // 🔹 Dividir dados em treino e teste (80/20)
        var splitData = SplitData(allData, testSize: 0.2);
        var trainingData = splitData.Train;
        var testData = splitData.Test;

        Console.WriteLine($"   Dados de treino: {trainingData.Count} amostras");
        Console.WriteLine($"   Dados de teste:  {testData.Count} amostras");

        // 🔹 Avaliar modelo principal
        var evaluationResults = evaluator.EvaluateModel(model, testData, trainingData);
        presenter.DisplayEvaluationResults(evaluationResults);

        // 🔹 Validação Cruzada (opcional - pode ser lento)
        Console.Write($"\n   Executar validação cruzada? (s/n): ");
        if (Console.ReadLine()?.ToLower() == "s")
        {
            evaluator.CrossValidate(allData, folds: 5);
        }
    }

    static (List<RatingData> Train, List<RatingData> Test) SplitData(List<RatingData> data, double testSize = 0.2)
    {
        var shuffled = data.OrderBy(x => Guid.NewGuid()).ToList();
        int testCount = (int)(data.Count * testSize);

        return (
            Train: shuffled.Skip(testCount).ToList(),
            Test: shuffled.Take(testCount).ToList()
        );
    }

}