using Cortex.Domain.Interfaces;
using Microsoft.ML;
using Microsoft.ML.Data;
using Microsoft.ML.Trainers;

namespace Cortex.Infrastructure.ML;

/// <summary>
/// ML.NET-based reranker that learns from user feedback
/// Uses FastTree binary classifier to predict query-document relevance
/// </summary>
public class MlNetReranker : IReranker
{
    private readonly MLContext _mlContext;
    private readonly string _modelPath;
    private ITransformer? _model;
    private readonly object _modelLock = new();

    public MlNetReranker(string modelPath = "reranker_model.zip")
    {
        _mlContext = new MLContext(seed: 42);
        _modelPath = modelPath;

        // Load existing model if available
        if (File.Exists(_modelPath))
        {
            try
            {
                _model = _mlContext.Model.Load(_modelPath, out _);
            }
            catch
            {
                // Model file corrupt or incompatible, will train new one
                _model = null;
            }
        }
    }

    public async Task<List<SearchResult>> RerankAsync(
        string query,
        List<SearchResult> results,
        CancellationToken cancellationToken = default)
    {
        if (_model == null || !results.Any())
        {
            return results; // No model trained yet, return original order
        }

        await Task.CompletedTask; // Make async

        lock (_modelLock)
        {
            // Prepare data for prediction
            var dataToPredict = results.Select(r => new RerankInput
            {
                Query = query,
                Content = r.Content,
                InitialScore = r.Score
            }).ToList();

            var dataView = _mlContext.Data.LoadFromEnumerable(dataToPredict);
            var predictions = _model.Transform(dataView);

            var scoredResults = _mlContext.Data.CreateEnumerable<RerankOutput>(predictions, reuseRowObject: false)
                .Zip(results, (prediction, result) =>
                {
                    result.Score = prediction.Score; // Update with ML score
                    return result;
                })
                .OrderByDescending(r => r.Score)
                .ToList();

            return scoredResults;
        }
    }

    public async Task TrainAsync(
        List<TrainingExample> trainingData,
        CancellationToken cancellationToken = default)
    {
        if (!trainingData.Any())
        {
            throw new ArgumentException("Training data cannot be empty", nameof(trainingData));
        }

        await Task.Run(() =>
        {
            lock (_modelLock)
            {
                // Convert training data to ML.NET format
                var mlTrainingData = trainingData.Select(example => new RerankInput
                {
                    Query = example.Query,
                    Content = example.Content,
                    InitialScore = example.InitialScore,
                    Label = example.Label
                }).ToList();

                var dataView = _mlContext.Data.LoadFromEnumerable(mlTrainingData);

                // Define training pipeline
                var pipeline = _mlContext.Transforms.Text
                    .FeaturizeText("QueryFeatures", nameof(RerankInput.Query))
                    .Append(_mlContext.Transforms.Text.FeaturizeText("ContentFeatures", nameof(RerankInput.Content)))
                    .Append(_mlContext.Transforms.Concatenate("Features",
                        "QueryFeatures",
                        "ContentFeatures",
                        nameof(RerankInput.InitialScore)))
                    .Append(_mlContext.BinaryClassification.Trainers.FastTree(
                        labelColumnName: nameof(RerankInput.Label),
                        featureColumnName: "Features",
                        numberOfLeaves: 20,
                        minimumExampleCountPerLeaf: 10,
                        learningRate: 0.2));

                // Train the model
                _model = pipeline.Fit(dataView);

                // Save the model
                _mlContext.Model.Save(_model, dataView.Schema, _modelPath);
            }
        }, cancellationToken);
    }

    public async Task<float> GetConfidenceScoreAsync(
        string query,
        string content,
        CancellationToken cancellationToken = default)
    {
        if (_model == null)
        {
            return 0.5f; // Neutral confidence if no model
        }

        await Task.CompletedTask;

        lock (_modelLock)
        {
            var input = new RerankInput
            {
                Query = query,
                Content = content,
                InitialScore = 0.5f
            };

            var predictionEngine = _mlContext.Model.CreatePredictionEngine<RerankInput, RerankOutput>(_model);
            var prediction = predictionEngine.Predict(input);

            return prediction.Probability;
        }
    }
}

/// <summary>
/// Input data for ML.NET reranking model
/// </summary>
public class RerankInput
{
    public string Query { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public float InitialScore { get; set; }
    public float Label { get; set; } // 1.0 for relevant (thumbs up), 0.0 for irrelevant (thumbs down)
}

/// <summary>
/// Output from ML.NET reranking model
/// </summary>
public class RerankOutput
{
    [ColumnName("Score")]
    public float Score { get; set; }

    [ColumnName("Probability")]
    public float Probability { get; set; }
}
