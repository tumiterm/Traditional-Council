// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the PagedResult class

#region Usings
using System;
using System.Collections.Generic;
using System.Linq;
#endregion

namespace ForekBase.Domain.Entities.Common
{
    /// <summary>
    /// One page of results together with the paging metadata a view needs to render
    /// navigation.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    public sealed class PagedResult<T>
    {
        /// <summary>Largest page size a caller may request.</summary>
        public const int MaxPageSize = 200;

        /// <summary>Page size used when a caller does not specify one.</summary>
        public const int DefaultPageSize = 25;

        /// <summary>
        /// Initializes a new instance of the <see cref="PagedResult{T}"/> class.
        /// </summary>
        /// <param name="items">The items on this page.</param>
        /// <param name="totalCount">The total number of matching items across all pages.</param>
        /// <param name="pageNumber">The 1-based page number.</param>
        /// <param name="pageSize">The page size in effect.</param>
        public PagedResult(IReadOnlyList<T> items, int totalCount, int pageNumber, int pageSize)
        {
            Items = items ?? Array.Empty<T>();
            TotalCount = totalCount < 0 ? 0 : totalCount;
            PageNumber = pageNumber < 1 ? 1 : pageNumber;
            PageSize = pageSize < 1 ? DefaultPageSize : pageSize;
        }

        /// <summary>Gets the items on this page.</summary>
        public IReadOnlyList<T> Items { get; }

        /// <summary>Gets the total number of matching items across all pages.</summary>
        public int TotalCount { get; }

        /// <summary>Gets the 1-based page number.</summary>
        public int PageNumber { get; }

        /// <summary>Gets the page size in effect.</summary>
        public int PageSize { get; }

        /// <summary>Gets the total number of pages, at least 1.</summary>
        public int TotalPages => TotalCount == 0 ? 1 : (int)Math.Ceiling(TotalCount / (double)PageSize);

        /// <summary>Gets a value indicating whether a previous page exists.</summary>
        public bool HasPrevious => PageNumber > 1;

        /// <summary>Gets a value indicating whether a further page exists.</summary>
        public bool HasNext => PageNumber < TotalPages;

        /// <summary>Gets the 1-based index of the first item on this page, or 0 when empty.</summary>
        public int FirstItemOnPage => TotalCount == 0 ? 0 : ((PageNumber - 1) * PageSize) + 1;

        /// <summary>Gets the 1-based index of the last item on this page, or 0 when empty.</summary>
        public int LastItemOnPage => TotalCount == 0 ? 0 : Math.Min(PageNumber * PageSize, TotalCount);

        /// <summary>
        /// Returns an empty page.
        /// </summary>
        /// <param name="pageNumber">The requested page number.</param>
        /// <param name="pageSize">The requested page size.</param>
        public static PagedResult<T> Empty(int pageNumber = 1, int pageSize = DefaultPageSize)
            => new(Array.Empty<T>(), 0, pageNumber, pageSize);

        /// <summary>
        /// Clamps a requested page size into the permitted range.
        /// </summary>
        /// <param name="requested">The size the caller asked for.</param>
        /// <returns>A size between 1 and <see cref="MaxPageSize"/>.</returns>
        public static int ClampPageSize(int requested)
            => requested <= 0 ? DefaultPageSize : Math.Min(requested, MaxPageSize);
    }
}
