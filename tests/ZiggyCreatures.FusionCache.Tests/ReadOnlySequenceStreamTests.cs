using System.Buffers;
using Xunit;
using ZiggyCreatures.Caching.Fusion.Internals;

namespace FusionCacheTests;

public class ReadOnlySequenceStreamTests
{
	private sealed class MemorySegment : ReadOnlySequenceSegment<byte>
	{
		public MemorySegment(ReadOnlyMemory<byte> memory)
		{
			Memory = memory;
		}

		public MemorySegment Append(ReadOnlyMemory<byte> memory)
		{
			var segment = new MemorySegment(memory)
			{
				RunningIndex = RunningIndex + Memory.Length
			};
			Next = segment;
			return segment;
		}
	}

	[Fact]
	public void ReadByteHandlesEmptyLeadingAndIntermediateSegments()
	{
		var first = new MemorySegment(ReadOnlyMemory<byte>.Empty);
		var last = first
			.Append(new byte[] { 10, 20 })
			.Append(ReadOnlyMemory<byte>.Empty)
			.Append(new byte[] { 30, 40 });

		var sequence = new ReadOnlySequence<byte>(first, 0, last, last.Memory.Length);
		using var stream = new ReadOnlySequenceStream(sequence);

		Assert.Equal(10, stream.ReadByte());
		Assert.Equal(20, stream.ReadByte());
		Assert.Equal(30, stream.ReadByte());
		Assert.Equal(40, stream.ReadByte());
		Assert.Equal(-1, stream.ReadByte());
	}

	[Fact]
	public void ReadByteAfterSeekToEmptyIntermediateSegmentDoesNotThrow()
	{
		var first = new MemorySegment(new byte[] { 1, 2 });
		var last = first
			.Append(ReadOnlyMemory<byte>.Empty)
			.Append(new byte[] { 3, 4 });

		var sequence = new ReadOnlySequence<byte>(first, 0, last, last.Memory.Length);
		using var stream = new ReadOnlySequenceStream(sequence);

		stream.Seek(2, SeekOrigin.Begin);
		Assert.Equal(3, stream.ReadByte());
		Assert.Equal(4, stream.ReadByte());
		Assert.Equal(-1, stream.ReadByte());
	}
}
