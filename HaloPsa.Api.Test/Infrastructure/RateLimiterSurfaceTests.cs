using AwesomeAssertions;
using HaloPsa.Api.RateLimiting;
using System.Net.Http.Headers;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace HaloPsa.Api.Test.Infrastructure;

public class RateLimiterSurfaceTests
{
	[Fact]
	public void TheRateLimiterSurface_ExposesNoRequestResponseHeadersOrContent()
	{
		Type[] forbidden = [typeof(HttpRequestMessage), typeof(HttpResponseMessage), typeof(HttpHeaders), typeof(HttpContent)];
		Type[] surface = [typeof(IRateLimiter), typeof(RateLimitAttempt), typeof(RateLimitResponse)];
		const BindingFlags publicMembers = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

		var exposed = surface
			.SelectMany(type => type.GetMembers(publicMembers))
			.SelectMany(ExposedTypes)
			.SelectMany(Flatten)
			.Where(type => forbidden.Any(type.IsAssignableTo))
			.Distinct()
			.ToList();

		_ = exposed.Should().BeEmpty();
	}

	[Fact]
	public void TheRateLimiterSurface_IsExactlyTheReviewedMembers()
	{
		Type[] surface = [typeof(IRateLimiter), typeof(RateLimitAttempt), typeof(RateLimitResponse)];
		const BindingFlags publicMembers = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

		var members = surface
			.SelectMany(type => type.GetMembers(publicMembers).Where(member => !IsAccessorDescribedByItsOwner(type, member)).Select(member => (type, member)))
			.Select(entry => $"{entry.type.Name}.{Describe(entry.member)}")
			.ToList();

		_ = members.Should().BeEquivalentTo(
		[
			"IRateLimiter.ApplyRateLimitingAsync(RateLimitAttempt, CancellationToken): Task",
			"IRateLimiter.OnResponse(RateLimitAttempt, RateLimitResponse): Void",
			"IRateLimiter.OnSendFailed(RateLimitAttempt, Exception): Void",
			"RateLimitAttempt..ctor(HttpMethod, Uri, Boolean)",
			"RateLimitAttempt.IsTokenRequest: Boolean { get; }",
			"RateLimitAttempt.Method: HttpMethod { get; }",
			"RateLimitAttempt.RequestUri: Uri { get; }",
			"RateLimitResponse..ctor(HttpStatusCode, RetryConditionHeaderValue)",
			"RateLimitResponse.RetryAfter: RetryConditionHeaderValue { get; }",
			"RateLimitResponse.StatusCode: HttpStatusCode { get; }"
		]);
	}

	private static bool IsAccessorDescribedByItsOwner(Type type, MemberInfo member)
		=> member is MethodInfo method
		&& type.GetMembers(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
			.Any(owner => owner switch
			{
				PropertyInfo property => property.GetMethod == method || property.SetMethod == method,
				EventInfo declaredEvent => declaredEvent.AddMethod == method || declaredEvent.RemoveMethod == method,
				_ => false
			});

	private static string Describe(MemberInfo member)
		=> member switch
		{
			PropertyInfo property => $"{property.Name}: {property.PropertyType.Name} {{ {DescribeAccessors(property)} }}",
			FieldInfo field => $"{field.Name}: {field.FieldType.Name}",
			EventInfo declaredEvent => $"{declaredEvent.Name}: {declaredEvent.EventHandlerType?.Name}",
			ConstructorInfo constructor => $"{constructor.Name}({DescribeParameters(constructor)})",
			MethodInfo method => $"{method.Name}({DescribeParameters(method)}): {method.ReturnType.Name}",
			_ => $"{member.MemberType} {member.Name}"
		};

	private static string DescribeParameters(MethodBase method)
		=> string.Join(", ", method.GetParameters().Select(parameter => parameter.ParameterType.Name));

	private static string DescribeAccessors(PropertyInfo property)
	{
		var accessors = new List<string>();

		if (property.GetMethod is { IsPublic: true })
		{
			accessors.Add("get;");
		}

		if (property.SetMethod is { IsPublic: true } setter)
		{
			var isInit = setter.ReturnParameter.GetRequiredCustomModifiers().Contains(typeof(IsExternalInit));
			accessors.Add(isInit ? "init;" : "set;");
		}

		return string.Join(" ", accessors);
	}


	private static IEnumerable<Type> ExposedTypes(MemberInfo member)
		=> member switch
		{
			PropertyInfo property => [property.PropertyType],
			FieldInfo field => [field.FieldType],
			MethodBase method => method.GetParameters().Select(parameter => parameter.ParameterType)
				.Concat(method is MethodInfo info ? [info.ReturnType] : []),
			_ => []
		};

	private static IEnumerable<Type> Flatten(Type type)
	{
		if (type.HasElementType)
		{
			return Flatten(type.GetElementType()!);
		}

		return type.IsGenericType ? type.GetGenericArguments().SelectMany(Flatten).Append(type) : [type];
	}
}
