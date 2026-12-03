using Azure;
using BiblioTrack.Data;
using BiblioTrack.Models;
using BiblioTrack.Models.Dto;
using BiblioTrack.Utility;
using Microsoft.EntityFrameworkCore;
using System.Net;

namespace BiblioTrack.Services
{
    public class BookService : IBookService
    {
        private readonly ApplicationDbContext _db;
        public BookService(ApplicationDbContext db)
        {
            _db = db;
        }
        public async Task<PagedResponse<Book>> GetBooksAsync(GetBooksRequest getBooksRequest)
        {
            try
            {
                IQueryable<Book> query = _db.Book.AsQueryable();

                if (!string.IsNullOrEmpty(getBooksRequest.Title))
                {
                    query = query.Where(b => b.Title.Contains(getBooksRequest.Title));
                }
                if (!string.IsNullOrEmpty(getBooksRequest.Author))
                {
                    query = query.Where(b => b.Author.Contains(getBooksRequest.Author));
                }
                if (!string.IsNullOrEmpty(getBooksRequest.ISBN))
                {
                    query = query.Where(b => b.Author.Contains(getBooksRequest.ISBN));
                }
                if (!string.IsNullOrEmpty(getBooksRequest.Publisher))
                {
                    query = query.Where(b => b.Publisher.Contains(getBooksRequest.Publisher));
                }
                if (!string.IsNullOrEmpty(getBooksRequest.Category))
                {
                    query = query.Where(b => b.Category.Contains(getBooksRequest.Category));
                }
     
                var totalRecords = await query.CountAsync();


                var books = query
                    .Skip((getBooksRequest.PageNumber - 1) * getBooksRequest.PageSize)
                    .Take(getBooksRequest.PageSize)
                    .ToList();


                var response = new PagedResponse<Book>
                {
                    PageNumber = getBooksRequest.PageNumber,
                    PageSize = getBooksRequest.PageSize,
                    TotalRecords = totalRecords,
                    Data = books
                };

                return response;
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }
        public async Task<PagedResponse<BorrowableBookDto>> GetBorrowableBooksAsync(GetBooksRequest getBooksRequest, string? userId = null)
        {
            try
            {
                var query = _db.Book
                            .Select(b => new BorrowableBookDto
                            {
                                BookId = b.BookId,
                                Title = b.Title,
                                Author = b.Author,
                                ISBN = b.ISBN,
                                Publisher = b.Publisher,
                                Category = b.Category,
                                ImageUrl = b.ImageUrl,
                                TotalCopies = _db.BookCopy.Count(c => c.BookId == b.BookId && c.Status == SD.Book_Copy_Status_Available),
                                IsUserFavorite = getBooksRequest.IncludeUserFavorites && userId != null ? _db.UserFavoriteBook.Any(f => f.BookId == b.BookId && f.UserId == userId) : (bool?)null
                            });


                if (!string.IsNullOrEmpty(getBooksRequest.Title))
                {
                    query = query.Where(b => b.Title.Contains(getBooksRequest.Title));
                }
                if (!string.IsNullOrEmpty(getBooksRequest.Author))
                {
                    query = query.Where(b => b.Author.Contains(getBooksRequest.Author));
                }
                if (!string.IsNullOrEmpty(getBooksRequest.ISBN))
                {
                    query = query.Where(b => b.Author.Contains(getBooksRequest.ISBN));
                }
                if (!string.IsNullOrEmpty(getBooksRequest.Publisher))
                {
                    query = query.Where(b => b.Publisher.Contains(getBooksRequest.Publisher));
                }
                if (!string.IsNullOrEmpty(getBooksRequest.Category))
                {
                    query = query.Where(b => b.Category.Contains(getBooksRequest.Category));
                }
                if (getBooksRequest.GetAvailableOnly)
                {
                    query = query.Where(b => b.TotalCopies > 0);
                }
                var totalRecords = await query.CountAsync();

                var booksWithCopies = query
                    .Skip((getBooksRequest.PageNumber - 1) * getBooksRequest.PageSize)
                    .Take(getBooksRequest.PageSize)
                    .ToList();

                var response = new PagedResponse<BorrowableBookDto>
                {
                    PageNumber = getBooksRequest.PageNumber,
                    PageSize = getBooksRequest.PageSize,
                    TotalRecords = totalRecords,
                    Data = booksWithCopies
                };

                return response;
            }
            catch (Exception ex)
            {
                return new PagedResponse<BorrowableBookDto>
                {
                    PageNumber = getBooksRequest.PageNumber,
                    PageSize = getBooksRequest.PageSize,
                    TotalRecords = 0,
                    Data = new List<BorrowableBookDto>()
                };
            }

        }
        public async Task<BorrowableBookDto> GetBorrowableBookByIdAsync(int bookId, string? userId = null)
        {
            try
            {
                var book = await _db.Book
                    .Where(b => b.BookId == bookId)
                    .Select(b => new BorrowableBookDto
                    {
                        BookId = b.BookId,
                        Title = b.Title,
                        Author = b.Author,
                        ISBN = b.ISBN,
                        Publisher = b.Publisher,
                        Category = b.Category,
                        ImageUrl = b.ImageUrl,
                        Description = b.Description,
                        AverageRating =b.AverageRating,
                        NumPages = b.NumPages,
                        RatingsCount = b.RatingsCount,
                        TotalCopies = _db.BookCopy.Count(c => c.BookId == b.BookId && c.Status == SD.Book_Copy_Status_Available),
                        IsUserFavorite = userId != null ? _db.UserFavoriteBook.Any(f => f.BookId == b.BookId && f.UserId == userId): (bool?)null
                    })
                    .FirstOrDefaultAsync();

                if (book == null)
                {
                    throw new Exception("Book not found");
                }
                return book;
            }
            catch(Exception ex)
            {
                throw new Exception(ex.Message);
            }

        }

        public async Task<ApiResponse> UpdateBookAsync(int bookId, BookUpdateDto bookUpdateDto)
        {
            var response = new ApiResponse();

            if (bookUpdateDto == null || bookUpdateDto.BookId != bookId)
            {
                response.IsSuccess = false;
                response.StatusCode = HttpStatusCode.BadRequest;
                return response;
            }

            try
            {
                Book? existingBook = _db.Book.FirstOrDefault(u => u.BookId == bookId);

                if (existingBook == null)
                {
                    response.IsSuccess = false;
                    response.StatusCode = HttpStatusCode.NotFound;
                    return response;
                }

                if (!string.IsNullOrWhiteSpace(bookUpdateDto.Title) &&
                    existingBook.Title != bookUpdateDto.Title)
                {
                    existingBook.Title = bookUpdateDto.Title;
                }

                if (!string.IsNullOrWhiteSpace(bookUpdateDto.Author) &&
                    existingBook.Author != bookUpdateDto.Author)
                {
                    existingBook.Author = bookUpdateDto.Author;
                }

                if (!string.IsNullOrWhiteSpace(bookUpdateDto.ISBN) &&
                    existingBook.ISBN != bookUpdateDto.ISBN)
                {
                    existingBook.ISBN = bookUpdateDto.ISBN;
                }

                if (!string.IsNullOrWhiteSpace(bookUpdateDto.Publisher) &&
                    existingBook.Publisher != bookUpdateDto.Publisher)
                {
                    existingBook.Publisher = bookUpdateDto.Publisher;
                }

                if (!string.IsNullOrWhiteSpace(bookUpdateDto.Category) &&
                    existingBook.Category != bookUpdateDto.Category)
                {
                    existingBook.Category = bookUpdateDto.Category;
                }

                if (bookUpdateDto.CreatedAt != default &&
                    existingBook.CreatedAt != bookUpdateDto.CreatedAt)
                {
                    existingBook.CreatedAt = bookUpdateDto.CreatedAt;
                }

                if (!string.IsNullOrEmpty(bookUpdateDto.ImageUrl) && 
                    existingBook.ImageUrl != bookUpdateDto.ImageUrl)
                {
                    existingBook.ImageUrl = bookUpdateDto.ImageUrl;
                }

                if (!string.IsNullOrEmpty(bookUpdateDto.Description) && 
                    existingBook.Description != bookUpdateDto.Description)
                {
                    existingBook.Description = bookUpdateDto.Description;
                }

                if (bookUpdateDto.NumPages > 0 && 
                    bookUpdateDto.NumPages != existingBook.NumPages)
                {
                    existingBook.NumPages = bookUpdateDto.NumPages;
                }

                _db.Book.Update(existingBook);
                await _db.SaveChangesAsync();

                response.IsSuccess = true;
                response.StatusCode = HttpStatusCode.NoContent;
                return response;
            }
            catch (Exception ex)
            {
                response.IsSuccess = false;
                response.ErrorMessages = [ex.ToString()];
                return response;
            }
        }

        public async Task<ApiResponse> DeleteBookAsync(int bookId)
        {
            var strategy = _db.Database.CreateExecutionStrategy();

            return await strategy.ExecuteAsync(async () =>
            {
                using (var transaction = await _db.Database.BeginTransactionAsync())
                {
                    try
                    {
                        var existingBook = await _db.Book.FirstOrDefaultAsync(u => u.BookId == bookId);

                        if (existingBook == null)
                        {
                            return new ApiResponse
                            {
                                IsSuccess = false,
                                StatusCode = HttpStatusCode.NotFound,
                                ErrorMessages = ["Book not found"]
                            };
                        }

                        var activeBorrowings = await _db.BookCopy
                            .Where(bc => bc.BookId == bookId)
                            .Join(_db.Borrowings,
                                bc => bc.CopyId,
                                b => b.CopyId,
                                (bc, b) => b)
                            .Where(b => b.Status == "Borrowed" || b.Status == "Reserved")
                            .AnyAsync();

                        if (activeBorrowings)
                        {
                            await transaction.RollbackAsync();
                            return new ApiResponse
                            {
                                IsSuccess = false,
                                StatusCode = HttpStatusCode.BadRequest,
                                ErrorMessages = ["Cannot delete book. There are active borrowings or reservations"]
                            };
                        }

                        var bookCopyIds = await _db.BookCopy
                            .Where(bc => bc.BookId == bookId)
                            .Select(bc => bc.CopyId)
                            .ToListAsync();

                        if (bookCopyIds.Any())
                        {
                            var borrowingsToDelete = await _db.Borrowings
                                .Where(b => bookCopyIds.Contains(b.CopyId))
                                .ToListAsync();
                            if(borrowingsToDelete.Count() > 0)
                            {
                                _db.Borrowings.RemoveRange(borrowingsToDelete);
                                await _db.SaveChangesAsync();
                            }
                           

                            var bookCopiesToDelete = await _db.BookCopy
                                .Where(bc => bc.BookId == bookId)
                                .ToListAsync();

                            _db.BookCopy.RemoveRange(bookCopiesToDelete);
                            await _db.SaveChangesAsync();
                        }

                        _db.Book.Remove(existingBook);
                        await _db.SaveChangesAsync();

                        await transaction.CommitAsync();

                        return new ApiResponse
                        {
                            IsSuccess = true,
                            StatusCode = HttpStatusCode.NoContent
                        };
                    }
                    catch (Exception ex)
                    {
                        await transaction.RollbackAsync();
                        return new ApiResponse
                        {
                            IsSuccess = false,
                            StatusCode = HttpStatusCode.InternalServerError,
                            ErrorMessages = [ex.ToString()]
                        };
                    }
                }
            });
        }
    }
}
