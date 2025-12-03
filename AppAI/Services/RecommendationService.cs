using AppAI.Models;
using Microsoft.ML;
using System.Linq;


namespace AppAI.Services
{
    public class RecommendationService
    {
        private readonly PredictionEngine<RatingData, RatingPrediction> _predictionEngine;
        private readonly Dictionary<uint, string> _destinationNames;
        private readonly Dictionary<uint, string> _destinationCountries; // ✅ NOVO
        private readonly Dictionary<uint, string> _userPreferences;
        private readonly List<RatingData> _allRatings;
        private readonly CountryPreferenceService _countryPreferenceService; // ✅ NOVO

        public RecommendationService(
            PredictionEngine<RatingData, RatingPrediction> predictionEngine,
            Dictionary<uint, string> destinationNames,
            Dictionary<uint, string> userPreferences,
            List<RatingData> allRatings,
            Dictionary<uint, string> destinationCountries) // ✅ NOVO PARÂMETRO
        {
            _predictionEngine = predictionEngine;
            _destinationNames = destinationNames;
            _userPreferences = userPreferences;
            _allRatings = allRatings;
            _destinationCountries = destinationCountries;
            _countryPreferenceService = new CountryPreferenceService(destinationCountries, allRatings);
        }

        public UserRecommendation GetRecommendationsForUser(uint userId, int topN = 10)
        {
            var userPreference = _userPreferences.ContainsKey(userId) ?
                               _userPreferences[userId] : "General";

            // ✅ ANALISAR PREFERÊNCIA DE PAÍS DO USUÁRIO
            var countryPreference = _countryPreferenceService.AnalyzeUserCountryPreference(userId);
            var preferredCountry = countryPreference.PreferredCountry;
            var preferenceStrength = _countryPreferenceService.GetPreferenceStrength(countryPreference.CountryPreferenceScore);

            // ✅ OBTER DESTINOS JÁ VISITADOS
            var visitedDestinations = GetVisitedDestinations(userId);

            // ✅ FILTRAR APENAS DESTINOS NÃO VISITADOS
            var unvisitedDestinations = _destinationNames.Keys
                .Where(destId => !visitedDestinations.Contains((int)destId))
                .ToList();

            Console.WriteLine($"🔍 User {userId}: {visitedDestinations.Count} visitados, {unvisitedDestinations.Count} disponíveis");
            Console.WriteLine($"🌍 Preferência de país: {preferredCountry} ({preferenceStrength})");

            // ✅ GERAR RECOMENDAÇÕES COM PESO POR PAÍS
            var recommendations = unvisitedDestinations
                .Select(destinationId =>
                {
                    var baseScore = _predictionEngine.Predict(new RatingData
                    {
                        UserId = (int)userId,
                        DestinationId = (int)destinationId
                    }).PredictedRating;

                    // ✅ APLICAR BÔNUS SE FOR DO PAÍS PREFERIDO
                    var destinationCountry = _destinationCountries.ContainsKey(destinationId) ?
                                           _destinationCountries[destinationId] : "Unknown";

                    var isPreferredCountry = destinationCountry.Equals(preferredCountry, StringComparison.OrdinalIgnoreCase);
                    var finalScore = isPreferredCountry ?
                        ApplyCountryBonus(baseScore, countryPreference.CountryPreferenceScore) :
                        baseScore;

                    return new
                    {
                        DestinationId = destinationId,
                        BaseScore = baseScore,
                        FinalScore = finalScore,
                        Country = destinationCountry,
                        IsPreferredCountry = isPreferredCountry
                    };
                })
                .OrderByDescending(r => r.FinalScore)
                .ThenByDescending(r => r.BaseScore) // Desempate pelo score original
                .Take(topN)
                .Select(r => new Recommendation
                {
                    DestinationId = r.DestinationId,
                    DestinationName = _destinationNames[r.DestinationId],
                    Country = r.Country,
                    Score = r.FinalScore,
                    Priority = GetPriorityLevel(r.FinalScore),
                    Reason = GetRecommendationReason(r.IsPreferredCountry, countryPreference),
                    IsPreferredCountry = r.IsPreferredCountry
                })
                .ToList();

            return new UserRecommendation
            {
                UserId = userId,
                UserPreference = userPreference,
                PreferredCountry = preferredCountry,
                Recommendations = recommendations,
                VisitedDestinationsCount = visitedDestinations.Count
            };
        }

        // ✅ APLICAR BÔNUS PARA DESTINOS NO PAÍS PREFERIDO
        private float ApplyCountryBonus(float baseScore, double countryPreferenceScore)
        {
            // Bônus proporcional à força da preferência do usuário
            // Exemplo: se preferenceScore = 0.8, adiciona 20% ao score
            var bonusMultiplier = 1.0f + (float)(countryPreferenceScore * 0.25); // Até 25% de bônus
            var boostedScore = baseScore * bonusMultiplier;

            // Não deixar ultrapassar 5.0
            return Math.Min(boostedScore, 5.0f);
        }

        // ✅ GERAR EXPLICAÇÃO PERSONALIZADA
        private string GetRecommendationReason(bool isPreferredCountry, UserCountryPreference countryPreference)
        {
            if (isPreferredCountry)
            {
                return countryPreference.CountryPreferenceScore >= 0.7 ?
                    $"🎯 Baseado na sua forte preferência por {countryPreference.PreferredCountry} ({countryPreference.PercentageInPreferredCountry:P0} das suas viagens)" :
                    $"🎯 Compatível com sua preferência por {countryPreference.PreferredCountry}";
            }

            return "🌍 Nova experiência internacional baseada no seu perfil";
        }

        private HashSet<int> GetVisitedDestinations(uint userId)
        {
            return new HashSet<int>(
                _allRatings
                    .Where(r => r.UserId == userId)
                    .Select(r => r.DestinationId)
            );
        }

        public bool UserExists(uint userId)
        {
            return _userPreferences.ContainsKey(userId);
        }

        public List<uint> GetAllUserIds()
        {
            return _userPreferences.Keys.OrderBy(id => id).ToList();
        }

        public List<VisitedDestination> GetUserHistory(uint userId)
        {
            return _allRatings
                .Where(r => r.UserId == userId)
                .OrderByDescending(r => r.Rating)
                .Select(r => new VisitedDestination
                {
                    DestinationId = (uint)r.DestinationId,
                    DestinationName = _destinationNames.ContainsKey((uint)r.DestinationId) ?
                                    _destinationNames[(uint)r.DestinationId] : $"Destino {r.DestinationId}",
                    Country = _destinationCountries.ContainsKey((uint)r.DestinationId) ?
                            _destinationCountries[(uint)r.DestinationId] : "Unknown",
                    Rating = r.Rating,
                    VisitDate = DateTime.Now.AddDays(-new Random().Next(1, 365))
                })
                .ToList();
        }

        // ✅ NOVO MÉTODO: OBTER ANÁLISE DE PAÍS DO USUÁRIO
        public UserCountryPreference GetUserCountryPreference(uint userId)
        {
            return _countryPreferenceService.AnalyzeUserCountryPreference(userId);
        }

        // ✅ NOVO MÉTODO: OBTER DISTRIBUIÇÃO DE PAÍSES
        public Dictionary<string, int> GetUserCountryDistribution(uint userId)
        {
            return _countryPreferenceService.GetUserCountryDistribution(userId);
        }

        private string GetPriorityLevel(float score)
        {
            return score switch
            {
                >= 4.5f => "ALTA PRIORIDADE",
                >= 4.0f => "Recomendado",
                >= 3.5f => "Sugerido",
                _ => "Opcional"
            };
        }
    }

}
