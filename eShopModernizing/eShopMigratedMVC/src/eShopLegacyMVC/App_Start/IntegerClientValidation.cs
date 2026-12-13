using System;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace eShopLegacyMVC
{
    // MVC 5 wrote data-val-number ("The field X must be a number.") on every numeric input, so jQuery validation
    // rejected "abc" in an int field before the form was posted. Core writes it only for float, double and decimal:
    // Stock, Restock, Max stock and the hidden Id lost their client-side check. This puts it back for the integer
    // types, with the same message Core uses for decimals. MIGRATION-LOG entry 27.
    public sealed class IntegerClientValidatorProvider : IClientModelValidatorProvider
    {
        public void CreateValidators(ClientValidatorProviderContext context)
        {
            var type = Nullable.GetUnderlyingType(context.ModelMetadata.ModelType) ?? context.ModelMetadata.ModelType;
            if (type == typeof(byte) || type == typeof(sbyte) || type == typeof(short) || type == typeof(ushort)
                || type == typeof(int) || type == typeof(uint) || type == typeof(long) || type == typeof(ulong))
            {
                context.Results.Add(new ClientValidatorItem { Validator = new IntegerClientValidator(), IsReusable = true });
            }
        }

        private sealed class IntegerClientValidator : IClientModelValidator
        {
            public void AddValidation(ClientModelValidationContext context)
            {
                Merge(context, "data-val", "true");
                Merge(context, "data-val-number",
                    context.ModelMetadata.ModelBindingMessageProvider.ValueMustBeANumberAccessor(context.ModelMetadata.GetDisplayName()));
            }

            private static void Merge(ClientModelValidationContext context, string key, string value)
            {
                if (!context.Attributes.ContainsKey(key))
                {
                    context.Attributes.Add(key, value);
                }
            }
        }
    }
}
