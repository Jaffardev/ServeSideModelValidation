using System.Collections;
using System.ComponentModel.DataAnnotations;
using CommonDto;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;


namespace WebApplication3;


 
public static class DeepValidator
{
    public static List<ValidationResult> GetErrors(object? obj, string path = "", HashSet<object>? visited = null)
    {
        var results = new List<ValidationResult>();
        visited ??= new HashSet<object>();

        if (obj == null || !visited.Add(obj) || obj is string || obj.GetType().IsValueType)
            return results;

        //Validate the current object
        var currentResults = new List<ValidationResult>();
        var context = new ValidationContext(obj);
        Validator.TryValidateObject(obj, context, currentResults, true);

        //Adjust the member names to include the path (e.g., "Items[0].Quantity")
        foreach (var res in currentResults)
        {
            var memberName = res.MemberNames.FirstOrDefault() ?? "";
            var fullPath = string.IsNullOrEmpty(path) ? memberName : $"{path}.{memberName}";
            results.Add(new ValidationResult(res.ErrorMessage, new[] { fullPath }));
        }

        // 3. Crawl deeper
        var properties = obj.GetType().GetProperties()
            .Where(p => p.PropertyType.IsClass && p.PropertyType != typeof(string));

        foreach (var prop in properties)
        {
            var value = prop.GetValue(obj);
            if (value == null) continue;

            // Handle Collections (Lists/Arrays)
            if (value is IEnumerable list && !(value is string))
            {
                int index = 0;
                foreach (var item in list)
                {
                    var listPath = string.IsNullOrEmpty(path)
                        ? $"{prop.Name}[{index}]"
                        : $"{path}.{prop.Name}[{index}]";

                    results.AddRange(GetErrors(item, listPath, visited));
                    index++;
                }
            }
            // Handle Single Nested Objects
            else
            {
                var nestedPath = string.IsNullOrEmpty(path) ? prop.Name : $"{path}.{prop.Name}";
                results.AddRange(GetErrors(value, nestedPath, visited));
            }
        }
        return results;
    }
}

 
public class DeepValidationFilter : IActionFilter
{
    public void OnActionExecuting(ActionExecutingContext context)
    {
        if (!context.ModelState.IsValid)
        {
            context.Result = new BadRequestObjectResult(context.ModelState);
            return;
        }

        foreach (var arg in context.ActionArguments.Values)
        {
            if (arg is null)
                continue;

            if (arg is IModelValidatable validatable)
            {
                var errors = DeepValidator.GetErrors(arg);

                foreach (var error in errors)
                {
                    var fullPath = error.MemberNames.FirstOrDefault() ?? "Validation";
                    context.ModelState.AddModelError(fullPath, error.ErrorMessage ?? "Invalid");
                }
            }
        }

        if (!context.ModelState.IsValid)
        {
            context.Result = new BadRequestObjectResult(context.ModelState);
        }
    }
    public void OnActionExecuted(ActionExecutedContext context) { }
}
