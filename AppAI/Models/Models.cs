using Microsoft.ML.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AppAI.Models
{
    // AppAI.Models/RatingData.cs
    public class RatingData
    {
        [LoadColumn(0)]
        public int UserId { get; set; }

        [LoadColumn(1)]
        public int DestinationId { get; set; }

        [LoadColumn(2)]
        public float Rating { get; set; }

        [LoadColumn(3)]
        public string UserType { get; set; }

        [LoadColumn(4)]
        public string Country { get; set; }
    }

    // AppAI.Models/RatingPrediction.cs
    public class RatingPrediction
    {
        [ColumnName("Score")] // O FAFM geralmente produz um 'Score' como previsão
        public float PredictedRating { get; set; }
    }

    public class Destination
    {
        public uint DestinationId { get; set; }
        public string Name { get; set; }
        public string Country { get; set; }
        public string Type { get; set; }
        public string Region { get; set; }
    }

    public class UserRecommendation
    {
        public uint UserId { get; set; }
        public string UserPreference { get; set; }
        public string PreferredCountry { get; set; }
        public List<Recommendation> Recommendations { get; set; } = new List<Recommendation>();
        public int VisitedDestinationsCount { get; set; }
        public int AvailableDestinationsCount { get; set; } 
    }

    public class Recommendation
    {
        public uint DestinationId { get; set; }
        public string DestinationName { get; set; }
        public string Country { get; set; }
        public float Score { get; set; }
        public string Priority { get; set; }
        public string Reason { get; set; }
        public bool IsPreferredCountry { get; set; }
    }
    public class UserCountryPreference
    {
        public uint UserId { get; set; }
        public string PreferredCountry { get; set; }
        public double CountryPreferenceScore { get; set; } // 0-1, quanto maior mais forte a preferência
        public int VisitsInPreferredCountry { get; set; }
        public double PercentageInPreferredCountry { get; set; } // % de visitas no país preferido
        public int TotalVisits { get; set; }
        public int UniqueCountriesVisited { get; set; }
    }

    // ✅ CLASSE PARA HISTÓRICO DE VISITAS
    public class VisitedDestination
    {
        public uint DestinationId { get; set; }
        public string DestinationName { get; set; }
        public string Country { get; set; }
        public float Rating { get; set; }
        public DateTime VisitDate { get; set; }
    }
    public class RatingDataWithKeys : RatingData // Herda da sua classe RatingData original
    {
        // Adiciona as colunas KeyType que são produzidas pela primeira parte da pipeline
        public uint UserIdKey { get; set; }
        public uint DestinationIdKey { get; set; }
        // Opcional, se você realmente precisa delas na classe de entrada/saída do PredictionEngine do MF
        // public uint UserTypeKey { get; set; }
        // public uint CountryKey { get; set; }
    }

    // Para a previsão intermediária do MF, embora não seja estritamente necessário se apenas usarmos a coluna "Score"
    public class MatrixFactorizationPrediction
    {
        [ColumnName("Score")]
        public float PredictedRating { get; set; }
    }

}
