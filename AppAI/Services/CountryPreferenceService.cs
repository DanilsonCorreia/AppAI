using AppAI.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AppAI.Services
{
    public class CountryPreferenceService
    {
        private readonly Dictionary<uint, string> _destinationCountries;
        private readonly List<RatingData> _allRatings;

        public CountryPreferenceService(Dictionary<uint, string> destinationCountries, List<RatingData> allRatings)
        {
            _destinationCountries = destinationCountries;
            _allRatings = allRatings;
        }

        // ✅ ANALISAR PREFERÊNCIA DE PAÍS DE CADA USUÁRIO
        public UserCountryPreference AnalyzeUserCountryPreference(uint userId)
        {
            var userRatings = _allRatings.Where(r => r.UserId == userId).ToList();

            if (!userRatings.Any())
            {
                return new UserCountryPreference
                {
                    UserId = userId,
                    PreferredCountry = "International",
                    CountryPreferenceScore = 0,
                    VisitsInPreferredCountry = 0,
                    PercentageInPreferredCountry = 0,
                    TotalVisits = 0,
                    UniqueCountriesVisited = 0
                };
            }

            // Agrupar visitas por país
            var countryVisits = userRatings
                .GroupBy(r => r.Country)
                .Select(g => new
                {
                    Country = g.Key,
                    VisitCount = g.Count(),
                    AverageRating = g.Average(r => r.Rating),
                    TotalRatings = g.Sum(r => r.Rating)
                })
                .OrderByDescending(x => x.VisitCount)
                .ThenByDescending(x => x.AverageRating)
                .ToList();

            var topCountry = countryVisits.First();
            var totalVisits = userRatings.Count;
            var visitsInTopCountry = topCountry.VisitCount;
            var percentageInTopCountry = (double)visitsInTopCountry / totalVisits;
            var uniqueCountries = countryVisits.Count;

            // Calcular score de preferência (0-1)
            double preferenceScore = CalculatePreferenceScore(percentageInTopCountry, topCountry.AverageRating, uniqueCountries);

            return new UserCountryPreference
            {
                UserId = userId,
                PreferredCountry = topCountry.Country,
                CountryPreferenceScore = preferenceScore,
                VisitsInPreferredCountry = visitsInTopCountry,
                PercentageInPreferredCountry = percentageInTopCountry,
                TotalVisits = totalVisits,
                UniqueCountriesVisited = uniqueCountries
            };
        }

        private double CalculatePreferenceScore(double percentage, double averageRating, int uniqueCountries)
        {
            // Fórmula: considerar % de visitas, rating médio e diversidade de países
            double percentageWeight = percentage * 0.6; // 60% peso na porcentagem
            double ratingWeight = (averageRating / 5.0) * 0.3; // 30% peso no rating
            double diversityWeight = (1.0 / Math.Max(uniqueCountries, 1)) * 0.1; // 10% peso na diversidade

            return Math.Min(1.0, percentageWeight + ratingWeight + diversityWeight);
        }

        // ✅ CLASSIFICAR FORÇA DA PREFERÊNCIA
        public string GetPreferenceStrength(double preferenceScore)
        {
            return preferenceScore switch
            {
                >= 0.8 => "MUITO FORTE",
                >= 0.6 => "FORTE",
                >= 0.4 => "MODERADA",
                >= 0.2 => "FRACA",
                _ => "NEUTRA"
            };
        }

        // ✅ OBTER TODOS OS DESTINOS DE UM PAÍS ESPECÍFICO
        public List<uint> GetDestinationsInCountry(string country)
        {
            return _destinationCountries
                .Where(kv => kv.Value.Equals(country, StringComparison.OrdinalIgnoreCase))
                .Select(kv => kv.Key)
                .ToList();
        }

        // ✅ OBTER DISTRIBUIÇÃO DE PAÍSES PARA UM USUÁRIO
        public Dictionary<string, int> GetUserCountryDistribution(uint userId)
        {
            return _allRatings
                .Where(r => r.UserId == userId)
                .GroupBy(r => r.Country)
                .ToDictionary(g => g.Key, g => g.Count());
        }

        // ✅ OBTER TOP PAÍSES VISITADOS POR UM USUÁRIO
        public List<(string Country, int VisitCount, float AverageRating)> GetTopCountriesForUser(uint userId, int topN = 5)
        {
            return _allRatings
                .Where(r => r.UserId == userId)
                .GroupBy(r => r.Country)
                .Select(g => (
                    Country: g.Key,
                    VisitCount: g.Count(),
                    AverageRating: g.Average(r => r.Rating)
                ))
                .OrderByDescending(x => x.VisitCount)
                .ThenByDescending(x => x.AverageRating)
                .Take(topN)
                .ToList();
        }

        // ✅ VERIFICAR SE USUÁRIO TEM PREFERÊNCIA FORTE POR UM PAÍS
        public bool HasStrongCountryPreference(uint userId, double threshold = 0.6)
        {
            var preference = AnalyzeUserCountryPreference(userId);
            return preference.CountryPreferenceScore >= threshold;
        }

        // ✅ OBTER RECOMENDAÇÕES ESPECÍFICAS POR PAÍS
        public List<uint> GetCountrySpecificRecommendations(uint userId, string country, List<uint> allDestinations, int maxRecommendations = 5)
        {
            var userPreference = AnalyzeUserCountryPreference(userId);
            var countryDestinations = GetDestinationsInCountry(country);

            // Filtrar destinos que o usuário já visitou
            var visitedDestinations = _allRatings
                .Where(r => r.UserId == userId)
                .Select(r => r.DestinationId)
                .ToHashSet();

            return countryDestinations
                .Where(dest => !visitedDestinations.Contains((int)dest))
                .Take(maxRecommendations)
                .ToList();
        }
    }
}
