using UnityEngine;

namespace ImCooked.Core
{
    /// <summary>Data for one ingredient: name, model (or greybox shape) and colors, and how its bad variant looks.</summary>
    [CreateAssetMenu(menuName = "I Am Cooked/Ingredient", fileName = "Ingredient")]
    public class IngredientDefinition : ScriptableObject
    {
        [SerializeField] private string _displayName = "Ingredient";

        [Header("Model")]
        [Tooltip("Shown while whole in place of the greybox shape. Scaled to Size; its first material is the skin, " +
                 "which takes the skin, dirt and rot colors.")]
        [SerializeField] private GameObject _model;

        [Header("Shape")]
        [SerializeField] private IngredientShape _shape = IngredientShape.Long;

        [Tooltip("Length (x), height (y) and depth (z) in metres.")]
        [SerializeField] private Vector3 _size = new Vector3(1.6f, 0.42f, 0.42f);

        [Header("Colors")]
        [SerializeField] private Color _skinColor = new Color(0.25f, 0.5f, 0.2f);
        [SerializeField] private Color _fleshColor = new Color(0.9f, 0.92f, 0.75f);
        [SerializeField] private Color _dirtColor = new Color(0.36f, 0.27f, 0.18f);

        [Tooltip("How much dirt tints the skin before washing.")]
        [SerializeField, Range(0f, 1f)] private float _rawDirtiness = 0.35f;

        [Header("Bad Variant")]
        [SerializeField] private BadTell _badTell = BadTell.Bruise;

        public string DisplayName => _displayName;
        public GameObject Model => _model;
        public IngredientShape Shape => _shape;
        public Vector3 Size => _size;
        public Color SkinColor => _skinColor;
        public Color FleshColor => _fleshColor;
        public BadTell BadTell => _badTell;
        public Color RawColor => Color.Lerp(_skinColor, _dirtColor, _rawDirtiness);
        public Color WashedColor => _skinColor;
    }
}
